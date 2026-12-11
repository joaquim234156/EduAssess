using EduAssess.Application.Security;
using EduAssess.Data;
using EduAssess.Data.Audit;
using EduAssess.Models.Global;
using EduAssess.Application.DTOs.User;
using EduAssess.Application.Services;
using EduAssess.Models.Local;
using EduAssess.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EduAssess.Application.Routes
{
    /// <summary>Rotas HTTP de autenticação.</summary>
    public static class AuthRoute
    {
        /// <summary>Registra as rotas HTTP da aplicação.</summary>
        /// <param name="app">Aplicação web em que os endpoints são registrados.</param>
        public static void AuthRoutes(this WebApplication app)
        {
            var route = app.MapGroup("auth").WithTags("Autenticação");

            route.MapPost("register",
                async (RegisterRequest req, AccountRegistrationService accounts, CancellationToken cancellationToken) =>
                {
                    if (!MiniValidation.MiniValidator.TryValidate(req, out var errors))
                        return Results.BadRequest(errors);

                    try
                    {
                        var user = await accounts.RegisterUserAsync(
                            req.name, req.email, req.cpf, req.tel, req.dataNascimento,
                            req.password, req.confirmPassword, cancellationToken);
                        return Results.Created($"/auth/users/{user.Id}", new
                        {
                            message = "Conta criada. Um usuário autorizado poderá atribuir seu perfil acadêmico.",
                            user = new { user.Id, user.Email, Role = user.Role.ToString() }
                        });
                    }
                    catch (AccountConflictException ex)
                    {
                        return Results.Conflict(new { message = ex.Message });
                    }
                    catch (ArgumentException ex)
                    {
                        return Results.BadRequest(new { message = ex.Message });
                    }
                })
                .WithSummary("Cria uma conta sem privilégios")
                .Produces(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status409Conflict)
                .RequireRateLimiting("public-auth");

            route.MapPost("users/managers",
                async (RegisterRequest req, AccountRegistrationService accounts, CancellationToken cancellationToken) =>
                {
                    if (!MiniValidation.MiniValidator.TryValidate(req, out var errors))
                        return Results.BadRequest(errors);

                    try
                    {
                        var user = await accounts.CreateManagerAsync(
                            UserRole.Admin, req.name, req.email, req.cpf, req.tel, req.dataNascimento,
                            req.password, req.confirmPassword, cancellationToken);
                        return Results.Created($"/auth/users/{user.Id}", new
                        {
                            message = "Gestor criado com sucesso.",
                            user = new { user.Id, user.Email, Role = user.Role.ToString() }
                        });
                    }
                    catch (AccountConflictException ex)
                    {
                        return Results.Conflict(new { message = ex.Message });
                    }
                    catch (ArgumentException ex)
                    {
                        return Results.BadRequest(new { message = ex.Message });
                    }
                })
                .RequireAuthorization("Admin")
                .WithSummary("Cria uma conta Gestor (somente Admin)")
                .Produces(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden);

            route.MapPost("users/professors",
                async (RegisterRequest req, AccountRegistrationService accounts, CancellationToken cancellationToken) =>
                {
                    if (!MiniValidation.MiniValidator.TryValidate(req, out var errors))
                        return Results.BadRequest(errors);

                    try
                    {
                        var user = await accounts.CreateProfessorAsync(
                            UserRole.Gestor, req.name, req.email, req.cpf, req.tel, req.dataNascimento,
                            req.password, req.confirmPassword, cancellationToken);
                        return Results.Created($"/auth/users/{user.Id}", new
                        {
                            message = "Professor criado com sucesso.",
                            user = new { user.Id, user.Email, Role = user.Role.ToString() }
                        });
                    }
                    catch (AccountConflictException ex)
                    {
                        return Results.Conflict(new { message = ex.Message });
                    }
                    catch (ArgumentException ex)
                    {
                        return Results.BadRequest(new { message = ex.Message });
                    }
                })
                .RequireAuthorization("Gestor")
                .WithSummary("Cria uma conta Professor (somente Gestor)")
                .Produces(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden);

            route.MapGet("users/pending-students",
                async (AppDbContext context, CancellationToken cancellationToken) =>
                    await context.Users.AsNoTracking()
                        .Where(user => user.Ativa && user.Role == UserRole.User)
                        .OrderBy(user => user.Name)
                        .Select(user => new { user.Id, user.Name, user.Email })
                        .ToListAsync(cancellationToken))
                .RequireAuthorization("AtribuirAluno")
                .WithSummary("Lista contas sem perfil acadêmico para atribuição como aluno");

            route.MapPost("users/{id:guid}/assign-student",
                async (Guid id, AccountRegistrationService accounts, ClaimsPrincipal principal, CancellationToken cancellationToken) =>
                {
                    var actorRole = principal.IsInRole("Admin") ? UserRole.Admin
                        : principal.IsInRole("Gestor") ? UserRole.Gestor
                        : UserRole.Professor;
                    // ALTERADO: o aluno é vinculado à instituição do token (claim). Sem ela não há onde vincular.
                    if (!Guid.TryParse(principal.FindFirst(AuditActorAccessor.InstitutionClaim)?.Value, out var institutionId))
                        return Results.BadRequest(new { message = "Selecione uma instituição antes de atribuir alunos." });
                    try
                    {
                        await accounts.AssignAsStudentAsync(actorRole, id, institutionId, null, cancellationToken);
                        return Results.NoContent();
                    }
                    catch (KeyNotFoundException ex)
                    {
                        return Results.NotFound(new { message = ex.Message });
                    }
                    catch (InvalidOperationException ex)
                    {
                        return Results.Conflict(new { message = ex.Message });
                    }
                })
                .RequireAuthorization("AtribuirAluno")
                .WithSummary("Atribui o perfil Aluno a uma conta existente")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status401Unauthorized)
                .Produces(StatusCodes.Status403Forbidden)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status409Conflict);

            route.MapPost("login",
                async Task<IResult> (LoginRequest req, AppDbContext context, IConfiguration config, AuditoriaService audit, HttpContext http, CancellationToken cancellationToken) =>
                {
                    if (!MiniValidation.MiniValidator.TryValidate(req, out var errors))
                        return Results.BadRequest(errors);

                    var normalizedEmail = req.email.Trim().ToLowerInvariant();
                    var user = await context.Users.FirstOrDefaultAsync(
                        u => u.Email.ToLower() == normalizedEmail && u.Ativa,
                        cancellationToken);
                    var ip = http.Connection.RemoteIpAddress?.ToString();
                    if (user == null || !user.VerifyPassword(req.password))
                    {
                        // NOVO: tentativa recusada também entra no histórico (só guarda o texto se parecer e-mail).
                        var shown = normalizedEmail.Length <= 150 && normalizedEmail.Contains('@') ? normalizedEmail : "(e-mail inválido)";
                        await audit.RegistrarAsync(AcaoAuditoria.FalhaAcesso, CategoriaAuditoria.Acesso, "Sessao",
                            new AuditActor(user?.Id, user?.Name ?? shown, user is null ? "" : UiFormat.RoleLabel(user.Role), null, ip), detalhes: "Login pela API recusado");
                        return Results.Unauthorized();
                    }
                    await audit.RegistrarAsync(AcaoAuditoria.Acesso, CategoriaAuditoria.Acesso, "Sessao",
                        new AuditActor(user.Id, user.Name, UiFormat.RoleLabel(user.Role), null, ip), user.Id.ToString(), user.Name, "Login pela API (JWT)");

                    var secret = config["JwtSettings:Secret"]!;
                    var token = TokenService.GenerateToken(user, secret);

                    return Results.Ok(new
                    {
                        message = "Login successful",
                        user = new { user.Id, user.Email, Role = user.Role.ToString() },
                        token
                    });
                })
                .RequireRateLimiting("public-auth").WithSummary("Autentica as credenciais e emite um token de acesso.");

            route.MapGet("users",
                async (AppDbContext context) =>
                {
                    var users = await context.Users.AsNoTracking().Where(u => u.Ativa).OrderBy(u => u.Name).Select(u => new { u.Id, u.Name, u.Email, u.Cpf, u.Telefone, u.DataNascimento, u.Ativa }).ToListAsync();
                    // ALTERADO (mascaramento): a API nunca devolve CPF/telefone inteiros (ex.: ***.***.***-01 e (85) *****-4321).
                    return Results.Ok(users.Select(u => new UserResponseDTO(u.Id, u.Name, u.Email, PiiMask.Cpf(u.Cpf), PiiMask.Phone(u.Telefone), u.DataNascimento, u.Ativa)));
                }
            ).RequireAuthorization("Gestao").WithSummary("Lista usuários ativos com seus dados básicos.");

            route.MapGet("users/{id:guid}",
                async (Guid id, AppDbContext context, ClaimsPrincipal principal, CancellationToken cancellationToken) =>
                {
                    var currentUserId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                    if (!principal.IsInRole("Admin") && !principal.IsInRole("Gestor") && currentUserId != id.ToString())
                        return Results.Forbid();

                    var user = await context.Users.FindAsync([id], cancellationToken);
                    if (user == null || !user.Ativa)
                        return Results.NotFound(new { message = "User not found" });
                    var userNow = new UserResponseDTO(user.Id, user.Name, user.Email, PiiMask.Cpf(user.Cpf), PiiMask.Phone(user.Telefone), user.DataNascimento, user.Ativa);   // ALTERADO: mascarado
                    return Results.Ok(userNow);
                }
            ).RequireAuthorization().WithSummary("Consulta os dados do usuário identificado.");

            route.MapPut("users/{id:guid}/update",
                async (Guid id, UserRequestPut req, AppDbContext context, ClaimsPrincipal userLogado, CancellationToken cancellationToken) =>
                {
                    if (!MiniValidation.MiniValidator.TryValidate(req, out var errors))
                        return Results.BadRequest(errors);

                    var currentUserId = userLogado.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                    var isAdmin = userLogado.IsInRole("Admin") || userLogado.IsInRole("Gestor");

                    if (!isAdmin && currentUserId != id.ToString())
                    {
                        return Results.Forbid();
                    }

                    var user = await context.Users.FindAsync(id);
                    if (user == null || !user.Ativa)
                        return Results.NotFound(new { message = "User not found" });

                    var normalizedEmail = req.email.Trim().ToLowerInvariant();
                    if (await context.Users.AnyAsync(u => u.Id != id && u.Email.ToLower() == normalizedEmail, cancellationToken))
                        return Results.BadRequest(new { message = "E-mail já cadastrado." });

                    user.Update(req.name, normalizedEmail);

                    await context.SaveChangesAsync(cancellationToken);
                    return Results.Ok(new
                    {
                        message = "User updated successfully",
                        user = new { user.Id, user.Email, Role = user.Role.ToString() }
                    });
                }
            ).RequireAuthorization().WithSummary("Atualiza o nome e o e-mail da conta.");

            route.MapPut("users/{id:guid}/updateAdmin",
                async (Guid id, UserRequestPutDetails req, AppDbContext context, CancellationToken cancellationToken) =>
                {
                    if (!MiniValidation.MiniValidator.TryValidate(req, out var errors))
                        return Results.BadRequest(errors);

                    var user = await context.Users.FindAsync([id], cancellationToken);
                    if (user == null || !user.Ativa)
                        return Results.NotFound(new { message = "User not found" });

                    if (req.role != user.Role)
                        return Results.BadRequest(new { message = "O perfil não pode ser alterado por esta rota." });

                    var normalizedEmail = req.email.Trim().ToLowerInvariant();
                    if (await context.Users.AnyAsync(u => u.Id != id && u.Email.ToLower() == normalizedEmail, cancellationToken))
                        return Results.BadRequest(new { message = "E-mail já cadastrado." });

                    user.Update(req.name, normalizedEmail);

                    await context.SaveChangesAsync(cancellationToken);
                    return Results.Ok(new
                    {
                        message = "User updated successfully",
                        user = new { user.Id, user.Email, user.Role }
                    });
                }
            ).RequireAuthorization("Admin").WithSummary("Atualiza o nome e o e-mail da conta com os dados recebidos.");

            route.MapPut("users/{id:guid}/UpdatePassword",
                async (Guid id, PasswordRequest req, AppDbContext context, ClaimsPrincipal userLogado) =>
                {
                    if (!MiniValidation.MiniValidator.TryValidate(req, out var errors))
                        return Results.BadRequest(errors);

                    var currentUserId = userLogado.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                    if (currentUserId != id.ToString())
                    {
                        return Results.Forbid();
                    }

                    var user = await context.Users.FindAsync(id);
                    if (user == null || !user.Ativa)
                        return Results.NotFound(new { message = "User not found" });

                    user.UpdatePassword(req.password, req.confirmPassword);

                    await context.SaveChangesAsync();
                    return Results.Ok(new
                    {
                        message = "User updated successfully",
                        user = new { user.Id, user.Email, user.Role }
                    });
                }
            ).RequireAuthorization().WithSummary("Atualiza a senha da própria conta.");

            route.MapDelete("users/{id:guid}",
                async (Guid id, AppDbContext context, ClaimsPrincipal principal) =>
                {
                    if (principal.FindFirst(ClaimTypes.NameIdentifier)?.Value == id.ToString())
                        return Results.BadRequest(new { message = "Você não pode desativar a própria conta." });

                    var user = await context.Users.FindAsync(id);

                    if (user == null || !user.Ativa)
                        return Results.NotFound(new { message = "User not found" });

                    user.Disable();

                    await context.SaveChangesAsync();
                    return Results.Ok(new { message = "User deleted successfully" });
                }
            ).RequireAuthorization("Admin").WithSummary("Desativa a conta identificada.");
        }
    }
}
