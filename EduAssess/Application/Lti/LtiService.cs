using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EduAssess.Application.Lti;

public sealed class LtiException(string message) : Exception(message);

/// <summary>Resultado de um lançamento válido: quem é a pessoa segundo o Moodle e para onde ela queria ir.</summary>
public sealed record LtiLaunch(LtiPlatform Platform, string Subject, string Email, string? Name, string? TargetLinkUri);

/// <summary>
/// NOVO — o "coração" do LTI 1.3 (ferramenta = EduAssess, plataforma = Moodle). O fluxo, em 3 passos:
///
///  1) O Moodle chama /lti/login (OIDC "login initiation") dizendo "vou lançar uma pessoa".
///     Nós geramos STATE e NONCE aleatórios, guardamos no servidor por 10 min e devolvemos o navegador ao Moodle.
///  2) O Moodle autentica a pessoa e envia o navegador de volta a /lti/launch com um id_token (JWT assinado por ele).
///  3) Aqui validamos o id_token: assinatura RS256 (chave pública do Moodle, baixada do JWKS configurado), emissor,
///     audiência (nosso client_id), validade, nonce (o mesmo que geramos), deployment_id e tipo de mensagem.
///     Só então confiamos no e-mail que veio nele.
///
/// O state é de USO ÚNICO (removido ao validar), o que impede reenviar o mesmo lançamento (replay).
/// Observação: state/nonce ficam em memória deste servidor. Com vários servidores atrás de balanceador, troque o
/// IMemoryCache por IDistributedCache (Redis).
/// </summary>
public sealed class LtiService(LtiOptions options, IMemoryCache cache, IHttpClientFactory http, IHostEnvironment env, ILogger<LtiService> logger)
{
    private const string MessageTypeClaim = "https://purl.imsglobal.org/spec/lti/claim/message_type";
    private const string VersionClaim = "https://purl.imsglobal.org/spec/lti/claim/version";
    private const string DeploymentClaim = "https://purl.imsglobal.org/spec/lti/claim/deployment_id";
    private const string TargetLinkClaim = "https://purl.imsglobal.org/spec/lti/claim/target_link_uri";

    private sealed record Pending(string Nonce, string Issuer, string ClientId);

    private LtiPlatform? FindPlatform(string? issuer, string? clientId) =>
        options.Platforms.FirstOrDefault(p =>
            string.Equals(p.Issuer.TrimEnd('/'), (issuer ?? "").TrimEnd('/'), StringComparison.OrdinalIgnoreCase)
            && (string.IsNullOrEmpty(clientId) || p.ClientId == clientId));

    /// <summary>Passo 1: monta a URL de autenticação do Moodle (com state e nonce novos).</summary>
    public string BuildAuthRedirect(string? iss, string? clientId, string? loginHint, string? messageHint, string redirectUri)
    {
        var platform = FindPlatform(iss, clientId) ?? throw new LtiException("Plataforma LTI não registrada.");
        if (string.IsNullOrWhiteSpace(loginHint)) throw new LtiException("login_hint ausente.");
        RequireSecureUrl(platform.AuthEndpoint, "AuthEndpoint");

        var state = RandomToken();
        var nonce = RandomToken();
        cache.Set("lti:state:" + state, new Pending(nonce, platform.Issuer, platform.ClientId), TimeSpan.FromMinutes(10));

        var query = new Dictionary<string, string?>
        {
            ["scope"] = "openid",
            ["response_type"] = "id_token",
            ["client_id"] = platform.ClientId,
            ["redirect_uri"] = redirectUri,
            ["login_hint"] = loginHint,
            ["state"] = state,
            ["response_mode"] = "form_post",
            ["nonce"] = nonce,
            ["prompt"] = "none",
        };
        if (!string.IsNullOrEmpty(messageHint)) query["lti_message_hint"] = messageHint;

        var separator = platform.AuthEndpoint.Contains('?') ? "&" : "?";
        return platform.AuthEndpoint + separator + string.Join("&", query.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value ?? "")}"));
    }

    /// <summary>Passo 3: valida o id_token e devolve a identidade confirmada.</summary>
    public async Task<LtiLaunch> ValidateLaunchAsync(string? idToken, string? state, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idToken) || string.IsNullOrWhiteSpace(state))
            throw new LtiException("Lançamento incompleto (id_token ou state ausente).");
        if (idToken.Length > 16_000) throw new LtiException("id_token grande demais.");

        // state de uso único
        var key = "lti:state:" + state;
        if (!cache.TryGetValue<Pending>(key, out var pending) || pending is null)
            throw new LtiException("Sessão de lançamento expirada ou já utilizada. Abra a atividade no Moodle novamente.");
        cache.Remove(key);

        var platform = FindPlatform(pending.Issuer, pending.ClientId) ?? throw new LtiException("Plataforma LTI não registrada.");

        var handler = new JsonWebTokenHandler();
        JsonWebToken unverified;
        try { unverified = handler.ReadJsonWebToken(idToken); }
        catch (Exception) { throw new LtiException("id_token malformado."); }
        if (unverified.Alg != SecurityAlgorithms.RsaSha256) throw new LtiException("Algoritmo de assinatura não aceito (use RS256).");

        var keys = await GetPlatformKeysAsync(platform, unverified.Kid, ct);
        var result = await handler.ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = platform.Issuer,
            ValidateAudience = true,
            ValidAudience = platform.ClientId,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = keys,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ClockSkew = TimeSpan.FromMinutes(2),
        });
        if (!result.IsValid)
        {
            logger.LogWarning("Lançamento LTI recusado ({Issuer}): {Reason}", platform.Issuer, result.Exception?.GetType().Name);
            throw new LtiException("Não foi possível validar o lançamento enviado pelo Moodle.");
        }

        var token = (JsonWebToken)result.SecurityToken;
        string Claim(string name) => token.TryGetPayloadValue<string>(name, out var v) ? v : "";

        // O nonce do token precisa ser o que NÓS geramos neste lançamento.
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Claim("nonce")), Encoding.UTF8.GetBytes(pending.Nonce)))
            throw new LtiException("nonce inválido.");
        if (Claim(VersionClaim) != "1.3.0") throw new LtiException("Versão LTI não suportada.");
        if (Claim(MessageTypeClaim) != "LtiResourceLinkRequest") throw new LtiException("Tipo de mensagem LTI não suportado.");

        var deployment = Claim(DeploymentClaim);
        if (platform.DeploymentIds.Count == 0 || !platform.DeploymentIds.Contains(deployment))
            throw new LtiException("deployment_id não autorizado.");

        // Com mais de uma audiência, o azp precisa ser o nosso client_id (exigência da especificação).
        if (token.Audiences.Count() > 1 && Claim("azp") != platform.ClientId) throw new LtiException("azp inválido.");

        var email = Claim("email").Trim().ToLowerInvariant();
        if (email.Length is 0 or > 150) throw new LtiException("O Moodle não enviou o e-mail da pessoa. Em Ferramenta externa, ative \"Compartilhar e-mail\".");

        return new LtiLaunch(platform, token.Subject ?? "", email, Claim("name"), Claim(TargetLinkClaim));
    }

    // ───────────── chaves públicas do Moodle (JWKS) ─────────────

    private async Task<IEnumerable<SecurityKey>> GetPlatformKeysAsync(LtiPlatform platform, string? kid, CancellationToken ct)
    {
        var cacheKey = "lti:jwks:" + platform.Issuer;
        if (cache.TryGetValue<IReadOnlyList<SecurityKey>>(cacheKey, out var cached) && cached is not null
            && (kid is null || cached.Any(k => k.KeyId == kid)))
            return cached;

        // Chave desconhecida: baixa de novo, mas no máximo 1 vez a cada 5 min (impede que um token falso force downloads).
        var throttleKey = "lti:jwks-fetched:" + platform.Issuer;
        if (cached is not null && cache.TryGetValue(throttleKey, out _)) return cached;

        RequireSecureUrl(platform.JwksUri, "JwksUri");
        var client = http.CreateClient("lti");
        var json = await client.GetStringAsync(platform.JwksUri, ct);
        var keys = new JsonWebKeySet(json).GetSigningKeys().ToList();
        if (keys.Count == 0) throw new LtiException("O Moodle não publicou chaves de assinatura.");

        cache.Set(cacheKey, (IReadOnlyList<SecurityKey>)keys, TimeSpan.FromHours(1));
        cache.Set(throttleKey, true, TimeSpan.FromMinutes(5));
        return keys;
    }

    // HTTPS é obrigatório (só em Desenvolvimento aceita http://localhost, para testar com um Moodle local).
    private void RequireSecureUrl(string url, string setting)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) throw new LtiException($"{setting} inválido na configuração.");
        if (uri.Scheme != Uri.UriSchemeHttps && !(env.IsDevelopment() && uri.Scheme == Uri.UriSchemeHttp))
            throw new LtiException($"{setting} precisa usar HTTPS.");
    }

    private static string RandomToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
}
