using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EduAssess.Application.Security;
using EduAssess.Data;
using EduAssess.Models;
using EduAssess.Models.Global;
using EduAssess.Models.Local;
using Microsoft.EntityFrameworkCore;

namespace EduAssess.Web;

public enum ImportRowStatus { Novo, Vinculado, Ignorado, Erro }

public sealed record ImportRowResult(int Line, string Name, string Email, ImportRowStatus Status, string Message);

public sealed record ImportReport(bool Committed, int Total, int Created, int Linked, int Skipped, int Errors, List<ImportRowResult> Rows)
{
    public bool HasErrors => Errors > 0;
    public int Importable => Created + Linked;
}

/// <summary>
/// NOVO — importação de alunos por planilha CSV (o jeito mais simples de "integrar" com qualquer sistema acadêmico:
/// quase todos exportam CSV). Serve ao painel (/alunos/importar) e à API (POST /importacao/alunos).
///
/// Fluxo em DUAS etapas, para ninguém importar errado sem ver:
///   1) commit = false  -> só valida e devolve um relatório linha a linha (nada é gravado);
///   2) commit = true   -> grava tudo de uma vez (um único SaveChanges = tudo ou nada): se houver QUALQUER linha com erro, nada é gravado.
///
/// Colunas aceitas (cabeçalho na 1ª linha, separador ; , ou tab, UTF-8 ou Windows-1252):
///   nome · email · cpf · telefone · data_nascimento (dd/mm/aaaa ou aaaa-mm-dd) · unidade (opcional: sigla ou nome do prédio)
///
/// Regras:
///  • Conta nova: nasce com perfil Aluno, vinculada à instituição em uso (e à unidade, se informada).
///  • Senha: ninguém recebe senha por planilha. Todos ganham a mesma senha ALEATÓRIA que nem o sistema guarda; a pessoa
///    entra em "Esqueci minha senha" (e-mail + telefone) e escolhe a dela.
///  • E-mail que já existe: conta sem perfil vira Aluno; aluno já existente só ganha o vínculo com a instituição; membro da
///    equipe (professor, gestor, admin) NÃO é alterado e a linha vira erro.
///  • CPF de outra conta -> erro. CPF/e-mail repetido dentro do próprio arquivo -> erro na segunda ocorrência.
/// </summary>
public sealed class StudentImportService(IDbContextFactory<AppDbContext> dbFactory, IConfiguration config)
{
    public const int MaxBytes = 1_000_000;
    public const int MaxRows = 1000;

    private static readonly Dictionary<string, string> HeaderAliases = new()
    {
        ["nome"] = "nome", ["name"] = "nome", ["aluno"] = "nome", ["nomecompleto"] = "nome",
        ["email"] = "email", ["emailinstitucional"] = "email", ["emailaluno"] = "email",
        ["cpf"] = "cpf",
        ["telefone"] = "telefone", ["celular"] = "telefone", ["fone"] = "telefone", ["whatsapp"] = "telefone", ["phone"] = "telefone",
        ["datanascimento"] = "nascimento", ["nascimento"] = "nascimento", ["datadenascimento"] = "nascimento", ["dtnascimento"] = "nascimento", ["birthdate"] = "nascimento",
        ["unidade"] = "unidade", ["predio"] = "unidade", ["campus"] = "unidade",
    };

    /// <summary>Texto do modelo de planilha que o gestor baixa (com BOM para o Excel abrir os acentos certos).</summary>
    public static string TemplateCsv() =>
        "nome;email;cpf;telefone;data_nascimento;unidade\r\n" +
        "Maria da Silva;maria.silva@exemplo.com;529.982.247-25;(85) 98888-7777;15/03/2004;Prédio Principal\r\n";

    /// <summary>UTF-8 (com ou sem BOM); se o arquivo não for UTF-8 válido (Excel antigo), lê como Windows-1252/Latin-1.</summary>
    public static string Decode(byte[] bytes)
    {
        var offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
        try { return new UTF8Encoding(false, true).GetString(bytes, offset, bytes.Length - offset); }
        catch (DecoderFallbackException) { return Encoding.Latin1.GetString(bytes, offset, bytes.Length - offset); }
    }

    public async Task<ImportReport> ImportAsync(Guid institutionId, Guid? defaultUnitId, byte[] file, bool commit, CancellationToken ct = default)
    {
        if (file.Length == 0) throw new ArgumentException("O arquivo está vazio.");
        if (file.Length > MaxBytes) throw new ArgumentException($"O arquivo passa de {UiFormat.Bytes(MaxBytes)}. Divida a planilha em partes.");

        var table = CsvTable.Parse(Decode(file));
        if (table.Count < 2) throw new ArgumentException("A planilha precisa do cabeçalho e de pelo menos uma linha de aluno.");
        if (table.Count - 1 > MaxRows) throw new ArgumentException($"Máximo de {MaxRows} alunos por importação. Divida a planilha.");

        // ── cabeçalho -> posição das colunas ──
        var columns = new Dictionary<string, int>();
        for (var i = 0; i < table[0].Length; i++)
            if (HeaderAliases.TryGetValue(Normalize(table[0][i]), out var key) && !columns.ContainsKey(key))
                columns[key] = i;
        var missing = new[] { "nome", "email", "cpf", "telefone", "nascimento" }.Where(c => !columns.ContainsKey(c)).ToList();
        if (missing.Count > 0)
            throw new ArgumentException("Faltam colunas no cabeçalho: " + string.Join(", ", missing.Select(m => m == "nascimento" ? "data_nascimento" : m)) + ".");

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        if (!await db.Instituicoes.AnyAsync(i => i.Id == institutionId && i.Ativa, ct))
            throw new InvalidOperationException("A instituição em uso não existe ou está inativa.");

        var units = await db.Unidades.AsNoTracking().Where(u => u.InstituicaoId == institutionId && u.Ativa)
            .Select(u => new { u.Id, u.Nome, u.Sigla, u.Slug }).ToListAsync(ct);
        if (defaultUnitId is Guid d && units.All(u => u.Id != d)) defaultUnitId = null;

        // ── 1) lê e valida cada linha (sem tocar no banco) ──
        var checkDigits = config.GetValue("Import:ValidateCpfDigits", true);
        var parsed = new List<Candidate>();
        var results = new List<ImportRowResult>();
        var seenEmails = new HashSet<string>();
        var seenCpfs = new HashSet<string>();

        for (var r = 1; r < table.Count; r++)
        {
            var row = table[r];
            var line = r + 1;   // número da linha na planilha (cabeçalho = 1)
            string Cell(string key) => columns.TryGetValue(key, out var idx) && idx < row.Length ? row[idx].Trim() : "";

            var name = Cell("nome");
            var email = Cell("email").ToLowerInvariant();
            var cpf = UiFormat.Digits(Cell("cpf"));
            var phone = UiFormat.Digits(Cell("telefone"));
            var birthText = Cell("nascimento");
            var unitText = Cell("unidade");

            string? error = null;
            if (row.All(string.IsNullOrWhiteSpace)) continue;   // linha em branco no meio/fim: ignora em silêncio
            if (name.Length is < 3 or > 100) error = "Nome deve ter entre 3 e 100 caracteres.";
            else if (email.Length is 0 or > 150 || !new EmailAddressAttribute().IsValid(email)) error = "E-mail inválido.";
            else if (cpf.Length != 11) error = "CPF deve ter 11 números.";
            else if (checkDigits && !CpfDigitsValid(cpf)) error = "CPF inválido (dígitos verificadores não conferem).";
            else if (phone.Length is < 10 or > 11) error = "Telefone deve ter 10 ou 11 números (DDD + número).";
            else if (!TryParseDate(birthText, out var birth)) error = "Data de nascimento inválida (use dd/mm/aaaa).";
            else if (!seenEmails.Add(email)) error = "E-mail repetido na planilha.";
            else if (!seenCpfs.Add(cpf)) error = "CPF repetido na planilha.";

            Guid? unitId = defaultUnitId;
            if (error is null && unitText.Length > 0)
            {
                var n = Normalize(unitText);
                var match = units.FirstOrDefault(u => Normalize(u.Sigla) == n || Normalize(u.Nome) == n || Normalize(u.Slug) == n);
                if (match is null) error = $"Unidade \"{unitText}\" não existe nesta instituição.";
                else unitId = match.Id;
            }

            if (error is not null)
            {
                results.Add(new ImportRowResult(line, name, email, ImportRowStatus.Erro, error));
                continue;
            }
            TryParseDate(birthText, out var date);
            parsed.Add(new Candidate(line, name, email, cpf, phone, date, unitId));
        }
        if (parsed.Count == 0 && results.Count == 0) throw new ArgumentException("Nenhum aluno encontrado na planilha.");

        // ── 2) compara com o que já existe (duas consultas em lote) ──
        var emails = parsed.Select(p => p.Email).ToList();
        var cpfIndexes = parsed.Select(p => PiiCrypto.BlindIndex(p.Cpf)!).ToList();
        var byEmail = (await db.Users.Where(u => emails.Contains(u.Email)).ToListAsync(ct)).ToDictionary(u => u.Email);
        var cpfOwners = (await db.Users.AsNoTracking().Where(u => u.CpfIndice != null && cpfIndexes.Contains(u.CpfIndice))
            .Select(u => new { u.CpfIndice, u.Email }).ToListAsync(ct))
            .GroupBy(x => x.CpfIndice!).ToDictionary(g => g.Key, g => g.Select(x => x.Email).ToHashSet());
        var links = (await db.UsuariosInstituicoes.Where(ui => ui.InstituicaoId == institutionId).ToListAsync(ct))
            .ToDictionary(ui => ui.UsuarioId);

        string? sharedHash = null;   // só gerado se for realmente gravar contas novas
        var created = 0; var linked = 0; var skipped = 0;

        foreach (var p in parsed)
        {
            var cpfIdx = PiiCrypto.BlindIndex(p.Cpf)!;
            var existing = byEmail.GetValueOrDefault(p.Email);

            // CPF já está em OUTRA conta (e-mail diferente)?
            if (cpfOwners.TryGetValue(cpfIdx, out var owners) && owners.Any(e => e != p.Email))
            {
                results.Add(new ImportRowResult(p.Line, p.Name, p.Email, ImportRowStatus.Erro, "Esse CPF já pertence a outra conta."));
                continue;
            }

            if (existing is null)
            {
                if (commit)
                {
                    sharedHash ??= BCrypt.Net.BCrypt.HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(36)));
                    var user = UserModel.CreateWithPasswordHash(p.Name, p.Email, p.Cpf, p.Phone, p.Birth, sharedHash, UserRole.Aluno);
                    db.Users.Add(user);
                    db.UsuariosInstituicoes.Add(new UsuarioInstituicaoModel(user.Id, institutionId, PapelInstituicao.Aluno, p.UnitId));
                }
                created++;
                results.Add(new ImportRowResult(p.Line, p.Name, p.Email, ImportRowStatus.Novo, "Conta de aluno será criada."));
                continue;
            }

            if (!existing.Ativa)
            {
                results.Add(new ImportRowResult(p.Line, p.Name, p.Email, ImportRowStatus.Erro, "Existe uma conta desativada com esse e-mail."));
                continue;
            }
            if (existing.Role is UserRole.Admin or UserRole.Gestor or UserRole.Professor)
            {
                results.Add(new ImportRowResult(p.Line, p.Name, p.Email, ImportRowStatus.Erro, "Esse e-mail é de um membro da equipe; não foi alterado."));
                continue;
            }

            var hasLink = links.TryGetValue(existing.Id, out var link) && link.Ativa;
            if (existing.Role == UserRole.Aluno && hasLink)
            {
                skipped++;
                results.Add(new ImportRowResult(p.Line, p.Name, p.Email, ImportRowStatus.Ignorado, "Já é aluno desta instituição."));
                continue;
            }

            if (commit)
            {
                if (existing.Role == UserRole.User) existing.AssignAsStudent();
                if (link is null) db.UsuariosInstituicoes.Add(new UsuarioInstituicaoModel(existing.Id, institutionId, PapelInstituicao.Aluno, p.UnitId));
                else link.Reativar(PapelInstituicao.Aluno, p.UnitId);
            }
            linked++;
            results.Add(new ImportRowResult(p.Line, p.Name, p.Email, ImportRowStatus.Vinculado,
                existing.Role == UserRole.User ? "Conta existente será promovida a aluno." : "Aluno existente será vinculado à instituição."));
        }

        // Tudo ou nada: se QUALQUER linha tem erro, nada é gravado (o relatório mostra o que corrigir na planilha).
        var ordered = results.OrderBy(r => r.Line).ToList();
        var errors = ordered.Count(r => r.Status == ImportRowStatus.Erro);
        var saved = commit && errors == 0;
        if (saved) await db.SaveChangesAsync(ct);

        return new ImportReport(saved, ordered.Count, created, linked, skipped, errors, ordered);
    }

    // ───────────── auxiliares ─────────────

    private sealed record Candidate(int Line, string Name, string Email, string Cpf, string Phone, DateOnly Birth, Guid? UnitId);

    private static readonly string[] DateFormats = ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "dd.MM.yyyy"];

    private static bool TryParseDate(string text, out DateOnly date)
    {
        if (DateOnly.TryParseExact(text.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            return date <= DateOnly.FromDateTime(DateTime.UtcNow) && date.Year >= 1900;
        return false;
    }

    /// <summary>Dígitos verificadores do CPF (módulo 11). Rejeita também 111.111.111-11 e parecidos.</summary>
    public static bool CpfDigitsValid(string d)
    {
        if (d.Length != 11 || d.Distinct().Count() == 1) return false;
        int Digit(int len)
        {
            var sum = 0;
            for (var i = 0; i < len; i++) sum += (d[i] - '0') * (len + 1 - i);
            var rest = sum * 10 % 11;
            return rest == 10 ? 0 : rest;
        }
        return Digit(9) == d[9] - '0' && Digit(10) == d[10] - '0';
    }

    /// <summary>minúsculas, sem acento, sem espaço/_/-/. — para casar "Data de Nascimento" com "data_nascimento".</summary>
    private static string Normalize(string? text)
    {
        var decomposed = (text ?? "").Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c)) sb.Append(c);
        return sb.ToString();
    }
}

/// <summary>Leitor de CSV simples (RFC 4180): aspas duplas, "" dentro de aspas, quebras de linha dentro de campo, ; , ou tab.</summary>
internal static class CsvTable
{
    public static List<string[]> Parse(string text)
    {
        var firstLine = text.Split('\n', 2)[0];
        var delimiter = new[] { ';', ',', '\t' }.OrderByDescending(c => firstLine.Count(x => x == c)).First();

        var rows = new List<string[]>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else cell.Append(c);
                continue;
            }
            if (c == '"') quoted = true;
            else if (c == delimiter) { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(cell.ToString()); cell.Clear();
                rows.Add(row.ToArray()); row.Clear();
            }
            else cell.Append(c);
        }
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); rows.Add(row.ToArray()); }
        return rows;
    }
}
