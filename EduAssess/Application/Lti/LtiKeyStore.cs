using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace EduAssess.Application.Lti;

/// <summary>
/// NOVO — par de chaves RSA da ferramenta. A parte PÚBLICA é publicada em /lti/jwks (o Moodle pede esse endereço ao
/// cadastrar a ferramenta). Nesta versão a ferramenta só RECEBE lançamentos, então a privada não assina nada ainda;
/// ela já fica pronta para os serviços LTI futuros (notas de volta ao Moodle, lista de alunos).
/// Produção: Lti:PrivateKeyPem obrigatória. Desenvolvimento: gera e guarda em App_Data/dev-lti-key.pem.
/// </summary>
public sealed class LtiKeyStore
{
    private readonly RSA rsa;
    public string KeyId { get; }

    private LtiKeyStore(RSA rsa)
    {
        this.rsa = rsa;
        // kid = início do hash da chave pública: muda sozinho se a chave mudar.
        KeyId = Convert.ToHexString(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo()), 0, 8).ToLowerInvariant();
    }

    public static LtiKeyStore Create(LtiOptions options, IHostEnvironment env, ILogger logger)
    {
        var rsa = RSA.Create();
        if (!string.IsNullOrWhiteSpace(options.PrivateKeyPem))
        {
            rsa.ImportFromPem(options.PrivateKeyPem);
            return new LtiKeyStore(rsa);
        }

        if (!env.IsDevelopment())
            throw new InvalidOperationException("Lti:Enabled está ligado, mas Lti:PrivateKeyPem não foi configurada (gere com: openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048).");

        var dir = Path.Combine(env.ContentRootPath, "App_Data");
        var file = Path.Combine(dir, "dev-lti-key.pem");
        Directory.CreateDirectory(dir);
        if (File.Exists(file)) rsa.ImportFromPem(File.ReadAllText(file));
        else
        {
            rsa.KeySize = 2048;
            File.WriteAllText(file, rsa.ExportPkcs8PrivateKeyPem());
            logger.LogWarning("Chave LTI de DESENVOLVIMENTO gerada em {File} (não versionada).", file);
        }
        return new LtiKeyStore(rsa);
    }

    /// <summary>JWKS só com a parte PÚBLICA (n e e). A privada nunca sai daqui.</summary>
    public object PublicJwks()
    {
        var p = rsa.ExportParameters(false);
        return new
        {
            keys = new[]
            {
                new
                {
                    kty = "RSA", use = "sig", alg = "RS256", kid = KeyId,
                    n = Base64UrlEncoder.Encode(p.Modulus), e = Base64UrlEncoder.Encode(p.Exponent)
                }
            }
        };
    }
}
