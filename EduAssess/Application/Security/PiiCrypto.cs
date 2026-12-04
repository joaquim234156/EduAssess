using System.Security.Cryptography;
using System.Text;

namespace EduAssess.Application.Security;

/// <summary>
/// NOVO (criptografia em repouso, nível de aplicação): protege dados pessoais sensíveis (CPF e telefone) ANTES de
/// eles chegarem ao banco. Mesmo que alguém copie o banco, o backup ou um dump SQL, vê só texto cifrado.
///
/// Como funciona (explicação para quem está aprendendo):
///  • Cifra: AES-256-GCM. É "autenticada": além de esconder o valor, detecta se alguém alterou o texto cifrado.
///  • Nonce: um número aleatório novo a cada gravação. Por isso gravar o MESMO CPF duas vezes gera textos diferentes
///    (ninguém descobre CPFs repetidos olhando o banco). A consequência: não dá para fazer WHERE Cpf = '...'.
///  • Índice cego (BlindIndex): para ainda conseguir perguntar "esse CPF já existe?", guardamos numa coluna à parte um
///    HMAC-SHA256 do CPF (uma "impressão digital" que não volta ao CPF sem a chave de índice). É só para comparar igualdade.
///  • Formato gravado: "enc1:&lt;idDaChave&gt;:&lt;base64(nonce + tag + cifrado)&gt;". O idDaChave permite ROTAÇÃO: depois de
///    trocar a chave, os dados antigos continuam legíveis com a chave anterior e são regravados com a nova.
///  • Dados antigos em texto puro (sem o prefixo "enc1:") continuam sendo lidos normalmente; o DatabaseInitializer
///    cifra todos eles na primeira execução após esta atualização.
///
/// Importante: isto NÃO substitui a criptografia do disco/banco (TDE, volume criptografado, backups cifrados). Ela é
/// responsabilidade de quem hospeda o PostgreSQL; veja SECURITY.md.
/// </summary>
public static class PiiCrypto
{
    public const string Prefix = "enc1:";
    private static readonly byte[] Aad = Encoding.UTF8.GetBytes("eduassess:pii:v1");

    private sealed record Ring(string CurrentId, Dictionary<string, byte[]> Keys, byte[] IndexKey);
    private static Ring? ring;

    public static bool IsConfigured => ring is not null;

    /// <summary>Chamado uma vez na inicialização (Program.cs). Cada chave precisa ter exatamente 32 bytes.</summary>
    public static void Configure(byte[] currentKey, byte[] indexKey, IEnumerable<byte[]>? previousKeys = null)
    {
        Require32(currentKey, "Pii:EncryptionKey");
        Require32(indexKey, "Pii:IndexKey");
        var keys = new Dictionary<string, byte[]>();
        var currentId = KeyId(currentKey);
        keys[currentId] = currentKey;
        foreach (var old in previousKeys ?? [])
        {
            Require32(old, "Pii:PreviousEncryptionKeys");
            keys[KeyId(old)] = old;
        }
        ring = new Ring(currentId, keys, indexKey);
    }

    public static bool IsEncrypted(string? stored) => stored is not null && stored.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>true quando o valor está cifrado com uma chave que não é mais a atual (precisa regravar).</summary>
    public static bool NeedsReencryption(string? stored)
    {
        if (!IsEncrypted(stored)) return true;
        var parts = stored!.Split(':');
        return parts.Length != 3 || parts[1] != Current.CurrentId;
    }

    public static string Encrypt(string plain)
    {
        if (string.IsNullOrEmpty(plain) || IsEncrypted(plain)) return plain;   // já cifrado: nunca cifra duas vezes
        var r = Current;
        var key = r.Keys[r.CurrentId];
        var nonce = RandomNumberGenerator.GetBytes(12);
        var data = Encoding.UTF8.GetBytes(plain);
        var cipher = new byte[data.Length];
        var tag = new byte[16];
        using (var aes = new AesGcm(key, 16))
            aes.Encrypt(nonce, data, cipher, tag, Aad);

        var blob = new byte[12 + 16 + cipher.Length];
        nonce.CopyTo(blob, 0);
        tag.CopyTo(blob, 12);
        cipher.CopyTo(blob, 28);
        return $"{Prefix}{r.CurrentId}:{Convert.ToBase64String(blob)}";
    }

    public static string Decrypt(string stored)
    {
        if (string.IsNullOrEmpty(stored) || !IsEncrypted(stored)) return stored;   // legado em texto puro
        var parts = stored.Split(':');
        if (parts.Length != 3) throw new CryptographicException("Valor cifrado em formato inválido.");
        if (!Current.Keys.TryGetValue(parts[1], out var key))
            throw new CryptographicException("A chave que cifrou este dado não está configurada (veja Pii:PreviousEncryptionKeys).");

        var blob = Convert.FromBase64String(parts[2]);
        if (blob.Length < 28) throw new CryptographicException("Valor cifrado truncado.");
        var nonce = blob.AsSpan(0, 12);
        var tag = blob.AsSpan(12, 16);
        var cipher = blob.AsSpan(28);
        var plain = new byte[cipher.Length];
        using (var aes = new AesGcm(key, 16))
            aes.Decrypt(nonce, cipher, tag, plain, Aad);   // lança se o texto foi adulterado
        return Encoding.UTF8.GetString(plain);
    }

    /// <summary>HMAC-SHA256 (hex) só dos dígitos do valor. Serve para "já existe?" sem guardar o CPF em claro.</summary>
    public static string? BlindIndex(string? value)
    {
        var digits = new string((value ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length == 0) return null;
        return Convert.ToHexString(HMACSHA256.HashData(Current.IndexKey, Encoding.UTF8.GetBytes(digits))).ToLowerInvariant();
    }

    private static Ring Current => ring
        ?? throw new InvalidOperationException("PiiCrypto não foi configurado. Chame PiiKeyResolver.Resolve na inicialização.");

    private static string KeyId(byte[] key) => Convert.ToHexString(SHA256.HashData(key), 0, 4).ToLowerInvariant();

    private static void Require32(byte[] key, string name)
    {
        if (key.Length != 32) throw new InvalidOperationException($"{name} deve ter exatamente 32 bytes (use base64 de 32 bytes aleatórios).");
    }
}
