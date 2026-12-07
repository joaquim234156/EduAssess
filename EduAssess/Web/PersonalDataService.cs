using System.Text.Json;
using System.Text.Json.Serialization;
using EduAssess.Application.Services;
using EduAssess.Data;
using EduAssess.Data.Audit;
using EduAssess.Models.Global;
using EduAssess.Models.Local;
using Microsoft.EntityFrameworkCore;

namespace EduAssess.Web;

/// <summary>
/// NOVO — direitos do titular da LGPD (art. 18) que a pessoa exerce sozinha, na tela "Minha conta":
///  • ACESSO / PORTABILIDADE: baixar um arquivo JSON com os próprios dados (conta, vínculos, matrículas, notas, treinos).
///  • ANONIMIZAÇÃO: a conta perde nome, e-mail, CPF, telefone, nascimento e foto, e deixa de poder entrar.
/// Os dois ficam registrados na auditoria (ação "Exportação de dados pessoais" / "Anonimização de conta").
///
/// Limites conscientes (explique ao titular e ao encarregado de dados):
///  • Matrículas e notas NÃO são apagadas: a instituição tem obrigação de guardar o histórico acadêmico (LGPD art. 16, I).
///    Elas passam a apontar para uma conta anonimizada.
///  • O histórico de atividades (auditoria) é imutável por desenho e pode conter o nome da época. A base legal é a
///    segurança e a obrigação legal; defina o prazo de retenção desses registros (veja docs/LGPD-OPERACAO.md).
///  • Contas Admin e Gestor não se anonimizam sozinhas (poderiam deixar a instituição sem administração): peça a outro administrador.
/// </summary>
public sealed class PersonalDataService(IDbContextFactory<AppDbContext> dbFactory, ImageStorageService images, AuditoriaService audit)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // mantém acentos legíveis no arquivo
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public async Task<byte[]> ExportAsync(Guid userId, AuditActor actor, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId && u.Ativa, ct)
            ?? throw new InvalidOperationException("Conta não encontrada.");

        var links = await db.UsuariosInstituicoes.AsNoTracking()
            .Where(x => x.UsuarioId == userId)
            .Select(x => new { Instituicao = x.Instituicao!.Nome, x.Papel, Unidade = x.Unidade != null ? x.Unidade.Nome : null, x.Ativa })
            .ToListAsync(ct);

        var enrollments = await db.Matriculas.AsNoTracking()
            .Where(m => m.UsuarioId == userId)
            .Select(m => new { Turma = m.Turma.Nome, m.DataMatricula, m.DataExpiracao, m.Ativa })
            .ToListAsync(ct);

        var grades = await db.Notas.AsNoTracking()
            .Where(n => n.UsuarioId == userId)
            .Select(n => new { n.Descricao, n.Valor, n.DataLancamento })
            .ToListAsync(ct);

        var practice = await db.ResultadosPratica.AsNoTracking()
            .Where(r => r.UsuarioId == userId)
            .Select(r => new { r.Titulo, r.DisciplinaNome, r.TotalQuestoes, r.Acertos, r.Nota, r.RealizadoEm, r.Contabilizar, r.Origem })
            .ToListAsync(ct);

        var package = new
        {
            geradoEmUtc = DateTime.UtcNow,
            aviso = "Dados pessoais exportados a pedido do titular (LGPD, art. 18). Contém dados sensíveis: guarde com cuidado.",
            conta = new
            {
                user.Id, user.Name, user.Email, user.Cpf, user.Telefone,
                dataNascimento = user.DataNascimento.ToString("yyyy-MM-dd"),
                perfil = user.Role.ToString(),
                temFotoDePerfil = images.HasAvatar(user.Id)
            },
            vinculosComInstituicoes = links,
            matriculas = enrollments,
            notas = grades,
            resultadosDeTreino = practice
        };

        await audit.RegistrarAsync(AcaoAuditoria.Exportacao, CategoriaAuditoria.Acesso, "Usuario", actor, userId.ToString(),
            "Dados pessoais", "Exportação dos próprios dados (JSON) pelo titular");
        return JsonSerializer.SerializeToUtf8Bytes(package, Json);
    }

    /// <summary>Anonimiza a conta do próprio usuário. Exige a senha atual. Lança exceções com mensagem clara para a tela.</summary>
    public async Task AnonymizeAsync(Guid userId, string password, string ip, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.Ativa, ct)
            ?? throw new InvalidOperationException("Conta não encontrada.");

        if (user.Role is UserRole.Admin or UserRole.Gestor)
            throw new InvalidOperationException("Contas de administração e gestão não podem ser anonimizadas por aqui. Peça a outro administrador.");
        if (string.IsNullOrEmpty(password) || !user.VerifyPassword(password))
            throw new UnauthorizedAccessException("Senha incorreta.");

        var role = user.Role.ToString();
        user.Anonymize();
        foreach (var link in await db.UsuariosInstituicoes.Where(x => x.UsuarioId == userId).ToListAsync(ct))
            link.Ativa = false;
        await db.SaveChangesAsync(ct);

        images.DeleteAvatar(userId);

        // O registro guarda só o ID e o rótulo anonimizado (o nome verdadeiro não é copiado para a trilha imutável).
        await audit.RegistrarAsync(AcaoAuditoria.Anonimizacao, CategoriaAuditoria.Sistema, "Usuario",
            new AuditActor(userId, "Usuário anonimizado", role, null, ip), userId.ToString(), "Usuário anonimizado",
            "Anonimização da própria conta a pedido do titular (LGPD, art. 18)");
    }
}
