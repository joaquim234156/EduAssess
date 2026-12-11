using System.Net;
using System.Security.Claims;
using EduAssess.Application.Lti;
using EduAssess.Data;
using EduAssess.Data.Audit;
using EduAssess.Application.Services;
using EduAssess.Models;
using EduAssess.Models.Global;
using EduAssess.Models.Local;
using EduAssess.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace EduAssess.Application.Routes.LtiRoutes;

/// <summary>
///   rotas do LTI 1.3 (integração com Moodle). Todas respondem 404 enquanto Lti:Enabled for false.
///   /lti/config  (GET)       valores para colar na tela "Ferramenta externa" do Moodle
///   /lti/jwks    (GET)       chave pública da ferramenta
///   /lti/login   (GET|POST)  passo 1 do fluxo (OIDC login initiation)
///   /lti/launch  (POST)      passo 3: valida o id_token e abre a sessão do painel
/// Quem entra por aqui é a pessoa que JÁ EXISTE no EduAssess (casada pelo e-mail). Não criamos conta automaticamente
/// (o Moodle não envia CPF nem telefone): use a importação de alunos por CSV antes.
/// </summary>
public static class LtiRoute
{
    /// <summary>Registra as rotas HTTP da aplicação.</summary>
    /// <param name="app">Aplicação web em que os endpoints são registrados.</param>
    public static void LtiRoutes(this WebApplication app)
    {
        var opt = app.Services.GetRequiredService<LtiOptions>();
        var group = app.MapGroup("/lti").WithTags("LTI 1.3");

        if (!opt.Enabled)
        {
            group.MapGet("{**rest}", () => Results.NotFound()).WithSummary("Retorna 404 quando a integração LTI está desativada.");
            group.MapPost("{**rest}", () => Results.NotFound()).DisableAntiforgery().WithSummary("Retorna 404 quando a integração LTI está desativada.");
            return;
        }

        string BaseUrl(HttpContext http) => (string.IsNullOrWhiteSpace(opt.BaseUrl) ? $"{http.Request.Scheme}://{http.Request.Host}" : opt.BaseUrl).TrimEnd('/');

        group.MapGet("jwks", (LtiKeyStore keys) => Results.Json(keys.PublicJwks())).WithSummary("Fornece o conjunto de chaves públicas da integração LTI.");

        group.MapGet("config", (HttpContext http, LtiKeyStore keys) =>
        {
            var b = BaseUrl(http);
            return Results.Json(new
            {
                titulo = "EduAssess",
                tool_url = b + "/",
                oidc_login_url = b + "/lti/login",
                redirect_uri = b + "/lti/launch",
                public_keyset_url = b + "/lti/jwks",
                observacao = "Cole estes valores em Moodle > Administração > Plugins > Ferramenta externa > Gerenciar ferramentas (LTI 1.3). Depois copie client_id, deployment_id e as URLs do Moodle para a seção Lti:Platforms do appsettings."
            });
        }).WithSummary("Fornece as URLs e os valores de configuração para cadastrar a ferramenta LTI.");

        async Task<IResult> Login(HttpContext http, LtiService lti)
        {
            var values = http.Request.HasFormContentType
                ? (await http.Request.ReadFormAsync()).ToDictionary(k => k.Key, v => v.Value.ToString())
                : http.Request.Query.ToDictionary(k => k.Key, v => v.Value.ToString());
            string V(string k) => values.TryGetValue(k, out var s) ? s : "";
            try
            {
                var url = lti.BuildAuthRedirect(V("iss"), V("client_id"), V("login_hint"), V("lti_message_hint"), BaseUrl(http) + "/lti/launch");
                http.Response.Headers.CacheControl = "no-store";
                return Results.Redirect(url);
            }
            catch (LtiException ex) { return ErrorPage(ex.Message, 400); }
        }
        group.MapGet("login", Login).RequireRateLimiting("public-auth").WithSummary("Inicia a autenticação LTI a partir dos parâmetros do Moodle.");
        group.MapPost("login", Login).DisableAntiforgery().RequireRateLimiting("public-auth").WithSummary("Inicia a autenticação LTI a partir dos dados de formulário do Moodle.");

        group.MapPost("launch", async (HttpContext http, LtiService lti, IDbContextFactory<AppDbContext> dbFactory, AuditoriaService audit) =>
        {
            var form = await http.Request.ReadFormAsync();
            var ip = http.Connection.RemoteIpAddress?.ToString();
            LtiLaunch launch;
            try { launch = await lti.ValidateLaunchAsync(form["id_token"].ToString(), form["state"].ToString(), http.RequestAborted); }
            catch (LtiException ex)
            {
                await audit.RegistrarAsync(AcaoAuditoria.FalhaAcesso, CategoriaAuditoria.Acesso, "Sessao",
                    new AuditActor(null, "LTI", "", null, ip), detalhes: "Lançamento LTI recusado: " + ex.Message);
                return ErrorPage(ex.Message, 403);
            }
            catch (HttpRequestException)
            {
                return ErrorPage("Não foi possível obter as chaves do Moodle agora. Tente novamente em instantes.", 502);
            }

            await using var db = await dbFactory.CreateDbContextAsync();
            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == launch.Email && u.Ativa);
            if (user is null)
            {
                await audit.RegistrarAsync(AcaoAuditoria.FalhaAcesso, CategoriaAuditoria.Acesso, "Sessao",
                    new AuditActor(null, launch.Email, "", null, ip), detalhes: "LTI: e-mail sem conta ativa no EduAssess");
                return ErrorPage("Não encontramos uma conta do EduAssess com o e-mail do seu Moodle. Peça à coordenação para cadastrar você.", 403);
            }

            // SEGURANÇA: por LTI só entram Aluno e Professor. Gestor e Admin precisam de senha: a confiança no e-mail
            // vindo do Moodle não deve bastar para contas que administram a instituição.
            if (user.Role is not (UserRole.Aluno or UserRole.Professor))
            {
                await audit.RegistrarAsync(AcaoAuditoria.FalhaAcesso, CategoriaAuditoria.Acesso, "Sessao",
                    new AuditActor(user.Id, user.Name, UiFormat.RoleLabel(user.Role), null, ip), user.Id.ToString(), user.Name, "LTI recusado: perfil exige senha");
                return ErrorPage("Seu perfil precisa entrar pelo login do EduAssess (com senha).", 403);
            }

            var institutionId = await ResolveInstitutionAsync(db, user.Id, launch.Platform.InstitutionId);
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Name),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role.ToString())
            };
            if (institutionId is Guid inst) claims.Add(new Claim(AuditActorAccessor.InstitutionClaim, inst.ToString()));

            await audit.RegistrarAsync(AcaoAuditoria.Acesso, CategoriaAuditoria.Acesso, "Sessao",
                new AuditActor(user.Id, user.Name, UiFormat.RoleLabel(user.Role), institutionId, ip), user.Id.ToString(), user.Name,
                $"Login via LTI 1.3 ({launch.Platform.Name})");

            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
                new AuthenticationProperties { IsPersistent = false, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8) });

            // Se a atividade do Moodle aponta para uma página do EduAssess (ex.: /praticar?codigo=PSI-26-10-9GN), vai direto
            // para ela. Só aceita o MESMO host (evita redirecionamento aberto).
            var target = UiFormat.HomePath(user.Role);
            if (Uri.TryCreate(launch.TargetLinkUri, UriKind.Absolute, out var t)
                && string.Equals(t.Authority, http.Request.Host.Value, StringComparison.OrdinalIgnoreCase)
                && UiAuthRoute.IsLocalUrl(t.PathAndQuery)
                && !t.AbsolutePath.StartsWith("/lti", StringComparison.OrdinalIgnoreCase)
                && t.AbsolutePath != "/")
                target = t.PathAndQuery;

            return Results.Redirect(target);
        }).DisableAntiforgery().RequireRateLimiting("public-auth").WithSummary("Valida o lançamento LTI e inicia a sessão do usuário elegível.");
    }

    private static async Task<Guid?> ResolveInstitutionAsync(AppDbContext db, Guid userId, Guid? preferred)
    {
        if (preferred is Guid p && await db.UsuariosInstituicoes.AnyAsync(ui => ui.UsuarioId == userId && ui.InstituicaoId == p && ui.Ativa))
            return p;
        return await db.UsuariosInstituicoes.AsNoTracking()
            .Where(ui => ui.UsuarioId == userId && ui.Ativa && ui.Instituicao!.Ativa)
            .OrderBy(ui => ui.Instituicao!.CriadaEm).Select(ui => (Guid?)ui.InstituicaoId).FirstOrDefaultAsync();
    }

    // Página de erro simples (sem Blazor): quem chega por LTI está dentro do Moodle e pode nem ter sessão aqui.
    private static IResult ErrorPage(string message, int status) =>
        Results.Content(
            "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">" +
            "<title>Não foi possível entrar | EduAssess</title></head>" +
            "<body style=\"font-family:system-ui,sans-serif;max-width:560px;margin:12vh auto;padding:0 20px;color:#12274d\">" +
            "<main><h1 style=\"font-size:1.4rem\">Não foi possível entrar pelo Moodle</h1>" +
            $"<p role=\"alert\">{WebUtility.HtmlEncode(message)}</p>" +
            "<p><a href=\"/login\" style=\"color:#0a3a8c\">Ir para o login do EduAssess</a></p></main></body></html>",
            "text/html; charset=utf-8", statusCode: status);
}
