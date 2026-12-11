using System.Security.Claims;
using EduAssess.Data;
using EduAssess.Models.Global;
using EduAssess.Web;
using Microsoft.EntityFrameworkCore;

namespace EduAssess.Application.Routes.ImportRoutes;

/// <summary>
/// NOVO — API de importação de alunos (para integrar um sistema acadêmico sem o painel).
///   POST /importacao/alunos?instituicaoId={guid}[&amp;unidadeId={guid}][&amp;confirmar=true]
///   Corpo: o CSV puro (Content-Type: text/csv). Acesso: Admin, ou Gestor vinculado à instituição.
/// Sem "confirmar=true" é só uma CONFERÊNCIA (nada é gravado). Com ele, grava tudo (tudo ou nada).
/// As regras são as do StudentImportService (as mesmas da tela /alunos/importar).
/// </summary>
public static class ImportRoute
{
    /// <summary>Registra as rotas HTTP da aplicação.</summary>
    /// <param name="app">Aplicação web em que os endpoints são registrados.</param>
    public static void ImportRoutes(this WebApplication app)
    {
        var route = app.MapGroup("/importacao").WithTags("Importação");

        route.MapPost("alunos",
            async (HttpRequest request, Guid instituicaoId, Guid? unidadeId, bool? confirmar,
                   StudentImportService importer, AppDbContext db, ClaimsPrincipal user, CancellationToken ct) =>
            {
                // Gestor só importa na PRÓPRIA instituição (Admin vale para qualquer uma).
                if (!user.IsInRole("Admin"))
                {
                    var userId = Guid.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : Guid.Empty;
                    var allowed = await db.UsuariosInstituicoes.AnyAsync(ui =>
                        ui.UsuarioId == userId && ui.InstituicaoId == instituicaoId && ui.Ativa && ui.Papel == PapelInstituicao.Gestor, ct);
                    if (!allowed) return Results.Forbid();
                }

                if (request.ContentLength > StudentImportService.MaxBytes)
                    return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

                // Lê o corpo com teto, mesmo quando o cliente não informa Content-Length.
                using var memory = new MemoryStream();
                var buffer = new byte[16 * 1024];
                int read;
                while ((read = await request.Body.ReadAsync(buffer, ct)) > 0)
                {
                    memory.Write(buffer, 0, read);
                    if (memory.Length > StudentImportService.MaxBytes)
                        return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
                }

                try
                {
                    var report = await importer.ImportAsync(instituicaoId, unidadeId, memory.ToArray(), confirmar == true, ct);
                    // Pediu para gravar (confirmar=true) mas havia linhas com erro: nada foi gravado -> 422 com o relatório.
                    return confirmar == true && !report.Committed ? Results.UnprocessableEntity(report) : Results.Ok(report);
                }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                {
                    return Results.BadRequest(new { message = ex.Message });
                }
            })
            .RequireAuthorization("Gestao").WithSummary("Confere o CSV de alunos e, quando solicitado, importa os registros validados.")
            .WithDescription("Sem confirmar=true, apenas confere o arquivo; com confirmar=true, grava os registros validados de forma atômica.");
    }
}
