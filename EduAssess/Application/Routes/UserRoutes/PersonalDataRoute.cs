using System.Security.Claims;
using EduAssess.Data.Audit;
using EduAssess.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace EduAssess.Application.Routes;

/// <summary>
/// NOVO (LGPD): rotas da tela "Minha conta → Meus dados e privacidade". Ficam como rotas HTTP (e não dentro do circuito Blazor)
/// porque baixar um arquivo e encerrar o cookie de sessão só são possíveis numa requisição HTTP de verdade.
///   GET  /ui/conta/meus-dados.json   baixa os próprios dados (exige login)
///   POST /ui/conta/anonimizar        anonimiza a própria conta (exige senha + digitar ANONIMIZAR) e encerra a sessão
/// </summary>
public static class PersonalDataRoute
{
    /// <summary>Registra as rotas HTTP da aplicação.</summary>
    /// <param name="app">Aplicação web em que os endpoints são registrados.</param>
    public static void PersonalDataRoutes(this WebApplication app)
    {
        app.MapGet("/ui/conta/meus-dados.json", async (HttpContext http, PersonalDataService service) =>
        {
            if (!TryUserId(http, out var userId)) return Results.Unauthorized();
            var actor = ActorOf(http, userId);
            var bytes = await service.ExportAsync(userId, actor, http.RequestAborted);
            http.Response.Headers.CacheControl = "no-store";   // arquivo com dados sensíveis: nada de cache
            return Results.File(bytes, "application/json; charset=utf-8", $"meus-dados-eduassess-{DateTime.UtcNow:yyyyMMdd}.json");
        }).RequireAuthorization().WithSummary("Exporta os dados pessoais do usuário autenticado.");

        app.MapPost("/ui/conta/anonimizar", async (HttpContext http, PersonalDataService service) =>
        {
            if (!TryUserId(http, out var userId)) return Results.Redirect("/login");
            var form = await http.Request.ReadFormAsync();
            if (!string.Equals(form["confirmacao"].ToString().Trim(), "ANONIMIZAR", StringComparison.Ordinal))
                return Results.Redirect("/conta?privacidade=confirmacao#privacidade");

            try
            {
                await service.AnonymizeAsync(userId, form["senha"].ToString(), http.Connection.RemoteIpAddress?.ToString() ?? "");
            }
            catch (UnauthorizedAccessException) { return Results.Redirect("/conta?privacidade=senha#privacidade"); }
            catch (InvalidOperationException) { return Results.Redirect("/conta?privacidade=perfil#privacidade"); }

            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/login");
        }).RequireAuthorization().WithSummary("Anonimiza a conta autenticada após a confirmação solicitada.").DisableAntiforgery().RequireRateLimiting("public-auth");
    }

    private static bool TryUserId(HttpContext http, out Guid id)
    {
        id = Guid.Empty;
        return http.User.Identity?.IsAuthenticated == true && Guid.TryParse(http.User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out id);
    }

    private static AuditActor ActorOf(HttpContext http, Guid userId)
    {
        Guid? inst = Guid.TryParse(http.User.FindFirst(AuditActorAccessor.InstitutionClaim)?.Value, out var i) ? i : null;
        return new AuditActor(userId, http.User.FindFirst(ClaimTypes.Name)?.Value ?? "", http.User.FindFirst(ClaimTypes.Role)?.Value ?? "",
            inst, http.Connection.RemoteIpAddress?.ToString());
    }
}
