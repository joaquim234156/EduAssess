using EduAssess.Application.DTOs.Curso;
using EduAssess.Application.Interfaces;
using EduAssess.Application.Services;
using EduAssess.Data;
using EduAssess.Models;
using Microsoft.EntityFrameworkCore;

namespace EduAssess.Application.Routes
{
    /// <summary>Rotas HTTP de Cursos.</summary>
    public static class CursosRoute
    {
        /// <summary>Registra as rotas HTTP da aplicação.</summary>
        /// <param name="app">Aplicação web em que os endpoints são registrados.</param>
        public static void CursosRoutes(this WebApplication app)
        {
            var route = app.MapGroup("cursos").WithTags("Cursos");

            route.MapPost("create",
                async (CursoRequest req, AppDbContext context) =>
                {
                    if (!MiniValidation.MiniValidator.TryValidate(req, out var errors))
                        return Results.BadRequest(errors);

                    var nome = req.nome.Trim();
                    if (await context.Cursos.AnyAsync(c => c.Ativo && c.Nome == nome))
                        return Results.BadRequest(new { message = "Curso já existente" });

                    var curso = new CursoModel(nome, (req.descricao ?? "").Trim(), req.duracaoEmAnos);
                    context.Cursos.Add(curso);
                    await context.SaveChangesAsync();

                    return Results.Ok(new { message = "Curso criado com sucesso", cursoId = curso.Id });
                }).RequireAuthorization("Gestao").WithSummary("Cadastra cursos com os dados recebidos.");

            route.MapGet("list",
                async (AppDbContext context) =>
                {
                    var cursos = await context.Cursos.AsNoTracking()
                        .Where(c => c.Ativo)
                        .OrderBy(c => c.Nome)
                        .Select(c => new CursoResponseDTO(c.Id, c.Nome, c.Descricao, c.DuracaoEmAnos, c.Ativo))
                        .ToListAsync();
                    return Results.Ok(cursos);
                }).RequireAuthorization("Gestao").WithSummary("Lista cursos disponíveis para o perfil autenticado.");

            route.MapGet("listDemo",
                async (ICursoService CursoService) =>
                {
                    var cursos = await CursoService.ListarCursosAsync();
                    return Results.Ok(new { message = "Cursos listados com sucesso", cursos });
                }).RequireAuthorization("Admin").WithSummary("Lista cursos disponíveis para o perfil autenticado.");

            route.MapGet("list/ativos",
                async (ICursoService CursoService) =>
                {
                    var cursos = await CursoService.ListarCursosAtivosAsync();
                    return Results.Ok(new { message = "Cursos ativos listados com sucesso", cursos });
                }).RequireAuthorization("Admin").WithSummary("Lista cursos ativos.");

            route.MapGet("list/inativos",
                async (ICursoService CursoService) =>
                {
                    var cursos = await CursoService.ListarCursosInativosAsync();
                    return Results.Ok(new { message = "Cursos inativos listados com sucesso", cursos });
                }).RequireAuthorization("Admin").WithSummary("Lista cursos inativos.");

            route.MapPut("update/{id:guid}",
                async (Guid id, CursoRequest req, AppDbContext context) =>
                {
                    if (!MiniValidation.MiniValidator.TryValidate(req, out var errors))
                        return Results.BadRequest(errors);

                    var curso = await context.Cursos.FindAsync(id);
                    if (curso == null || !curso.Ativo)
                        return Results.NotFound(new { message = "Curso não encontrado" });

                    var nome = req.nome.Trim();
                    if (await context.Cursos.AnyAsync(c => c.Ativo && c.Nome == nome && c.Id != id))
                        return Results.BadRequest(new { message = "Já existe um curso ativo com esse nome" });

                    curso.Update(nome, (req.descricao ?? "").Trim(), req.duracaoEmAnos);
                    await context.SaveChangesAsync();
                    return Results.Ok(new
                    {
                        message = "Curso atualizado com sucesso",
                        curso = new { curso.Id, curso.Nome, curso.Descricao, curso.DuracaoEmAnos }
                    });
                }).RequireAuthorization("Gestao").WithSummary("Atualiza cursos conforme os dados recebidos.");

            route.MapDelete("delete/{id:Guid}",
                async (Guid id, ICursoService cursoService) =>
                {
                    var deleted = await cursoService.DeletarCursoAsync(id);
                    if (!deleted)
                    {
                        return Results.NotFound(new { message = "Curso não encontrada" });
                    }
                    return Results.Ok(new { message = "Curso deletado com sucesso" });
                }).RequireAuthorization("Admin").WithSummary("Desativa ou remove cursos conforme o identificador informado.");


            route.MapPut("ativar/{id:guid}",
               async (Guid id, ICursoService CursoService) =>
               {
                   var enable = await CursoService.AtivarCursoAsync(id);
                   if (!enable)
                       return Results.NotFound(new { message = "Curso não encontrado ou já ativo" });
                   return Results.Ok(new { message = "Curso ativado com sucesso" });
               }).RequireAuthorization("Admin").WithSummary("Ativa cursos conforme o identificador informado.");

            route.MapGet("get/{nome}",
                async (string nome, AppDbContext context) =>
                {
                    var curso = await context.Cursos.AsNoTracking().FirstOrDefaultAsync(c => c.Ativo && c.Nome == nome);
                    if (curso == null)
                        return Results.NotFound(new { message = "Curso não encontrado" });

                    return Results.Ok(new
                    {
                        message = "Curso encontrado com sucesso",
                        curso = new { curso.Id, curso.Nome, curso.Descricao, curso.DuracaoEmAnos }
                    });
                }).RequireAuthorization("Gestao").WithSummary("Consulta os dados do curso identificado pela rota.");

            route.MapGet("get/{id:guid}",
                async (Guid id, ICursoService CursoService) =>
                {
                var curso = await CursoService.ObterCursoPorIdAsync(id);
                    if (curso == null || !curso.Ativo)
                        return Results.Ok(new { message = "Curso não encontrado" });
                    return Results.Ok(new
                    {
                        message = "curso encontrado com sucesso",
                        curso = new
                        {
                            curso.Id,
                            curso.Nome,
                            curso.Descricao,
                            curso.DuracaoEmAnos
                        }
                    });
                }).RequireAuthorization("Admin").WithSummary("Consulta os dados do curso identificado pela rota.");
        }
    }
}
