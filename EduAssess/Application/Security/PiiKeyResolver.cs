using System.Security.Cryptography;
using System.Text.Json;

namespace EduAssess.Application.Security;

/// <summary>
/// NOVO: descobre as chaves de criptografia de dados pessoais, no mesmo espírito do JwtSecretResolver.
///  • Produção: Pii:EncryptionKey e Pii:IndexKey são OBRIGATÓRIAS (variáveis Pii__EncryptionKey e Pii__IndexKey ou cofre
///    de segredos). Cada uma é base64 de 32 bytes aleatórios. Gere com:  openssl rand -base64 32
///  • Desenvolvimento: se faltarem, gera as duas uma única vez e guarda em App_Data/dev-pii-keys.json (pasta fora do Git).
///  • Rotação: coloque a chave nova em Pii:EncryptionKey e a antiga em Pii:PreviousEncryptionKeys (lista separada por
///    vírgula). Na próxima inicialização os dados são regravados com a chave nova. Pii:IndexKey NUNCA deve mudar
///    (ela é a "impressão digital" do CPF; trocar exige recalcular o índice de todo mundo).
/// </summary>
public static class PiiKeyResolver
{
    public static void Resolve(IConfiguration config, IHostEnvironment env, ILogger logger)
    {
        var enc = Decode(config["Pii:EncryptionKey"], "Pii:EncryptionKey");
        var idx = Decode(config["Pii:IndexKey"], "Pii:IndexKey");
        var previous = (config["Pii:PreviousEncryptionKeys"] ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(k => Decode(k, "Pii:PreviousEncryptionKeys")!)
            .ToList();

        if (enc is null || idx is null)
        {
            if (!env.IsDevelopment())
                throw new InvalidOperationException(
                    "Pii:EncryptionKey e Pii:IndexKey não configuradas. Defina duas chaves aleatórias de 32 bytes em base64 " +
                    "(ex.: variáveis de ambiente Pii__EncryptionKey e Pii__IndexKey) antes de iniciar em produção.");

            var dir = Path.Combine(env.ContentRootPath, "App_Data");
            var file = Path.Combine(dir, "dev-pii-keys.json");
            Directory.CreateDirectory(dir);
            Dictionary<string, string>? stored = null;
            if (File.Exists(file))
            {
                try { stored = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(file)); } catch (JsonException) { }
            }
            if (stored is null || !stored.ContainsKey("EncryptionKey") || !stored.ContainsKey("IndexKey"))
            {
                stored = new()
                {
                    ["EncryptionKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                    ["IndexKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                };
                File.WriteAllText(file, JsonSerializer.Serialize(stored));
                logger.LogWarning("Chaves de criptografia de DESENVOLVIMENTO geradas em {File}. Não são versionadas; apagar o arquivo torna ilegíveis os CPF/telefones já gravados.", file);
            }
            enc ??= Convert.FromBase64String(stored["EncryptionKey"]);
            idx ??= Convert.FromBase64String(stored["IndexKey"]);
        }

        PiiCrypto.Configure(enc, idx, previous);
    }

    private static byte[]? Decode(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        try { return Convert.FromBase64String(value.Trim()); }
        catch (FormatException) { throw new InvalidOperationException($"{name} não é um base64 válido."); }
    }
}
