using EduAssess.Application.Interfaces;
using EduAssess.Application.Lti;
using EduAssess.Application.Security;
using EduAssess.Application.Routes;
using EduAssess.Application.Routes.ImportRoutes;
using EduAssess.Application.Routes.InstituicaoRoutes;
using EduAssess.Application.Routes.LtiRoutes;
using EduAssess.Application.Routes.UnidadeRoutes;
using EduAssess.Application.Routes.UsuarioInstituicaoRoutes;
using EduAssess.Application.Services;
using EduAssess.Components;
using EduAssess.Converters;
using EduAssess.Data;
using EduAssess.Data.Audit;
using EduAssess.Models.Local;
using EduAssess.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// ───────────── Segredo JWT (nunca versionado) ─────────────
var bootLogger = LoggerFactory.Create(l => l.AddConsole()).CreateLogger("Startup");
var jwtSecret = JwtSecretResolver.Resolve(builder.Configuration, builder.Environment, bootLogger);
builder.Configuration["JwtSettings:Secret"] = jwtSecret;

// NOVO (criptografia em repouso): chaves que protegem CPF e telefone no banco. Produção exige Pii:EncryptionKey e
// Pii:IndexKey (veja PiiKeyResolver). Precisa rodar ANTES de qualquer acesso ao banco.
PiiKeyResolver.Resolve(builder.Configuration, builder.Environment, bootLogger);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new DateOnlyPtBrJsonConverter());
});

// ───────────── Autenticação: cookie (painel web) + JWT (API) ─────────────
const string SmartScheme = "CookieOuJwt";

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = SmartScheme;
    options.DefaultAuthenticateScheme = SmartScheme;
    options.DefaultChallengeScheme = SmartScheme;
})
.AddPolicyScheme(SmartScheme, "Cookie ou JWT", options =>
{
    options.ForwardDefaultSelector = context =>
    {
        var header = context.Request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? JwtBearerDefaults.AuthenticationScheme
            : CookieAuthenticationDefaults.AuthenticationScheme;
    };
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1)
    };
})
.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.Cookie.Name = "eduassess.auth";
    options.Cookie.HttpOnly = true;        
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.LoginPath = "/login";
    options.AccessDeniedPath = "/acesso-negado";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Events = new CookieAuthenticationEvents
    {
        // Chamadas de API recebem 401/403 em vez de redirecionamento para a página de login.
        OnRedirectToLogin = context =>
        {
            if (ApiPaths.IsApi(context.Request.Path)) context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            else context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        },
        OnRedirectToAccessDenied = context =>
        {
            if (ApiPaths.IsApi(context.Request.Path)) context.Response.StatusCode = StatusCodes.Status403Forbidden;
            else context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        },
        // A cada requisição confirma que a conta segue ativa e sincroniza nome, e-mail e perfil com o banco.
        OnValidatePrincipal = async context =>
        {
            var idClaim = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(idClaim, out var userId))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var factory = context.HttpContext.RequestServices.GetRequiredService<IDbContextFactory<AppDbContext>>();
            await using var db = await factory.CreateDbContextAsync();
            var row = await db.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.Name, u.Email, u.Role, u.Ativa })
                .FirstOrDefaultAsync();

            if (row is null || !row.Ativa)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var current = context.Principal!;
            if (current.FindFirst(ClaimTypes.Role)?.Value != row.Role.ToString()
                || current.FindFirst(ClaimTypes.Name)?.Value != row.Name
                || current.FindFirst(ClaimTypes.Email)?.Value != row.Email)
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim(ClaimTypes.Name, row.Name),
                    new Claim(ClaimTypes.Email, row.Email),
                    new Claim(ClaimTypes.Role, row.Role.ToString())
                };
                // NOVO: a instituição escolhida (claim) precisa sobreviver à recriação da identidade.
                var institutionClaim = current.FindFirst(AuditActorAccessor.InstitutionClaim);
                if (institutionClaim is not null) claims.Add(new Claim(institutionClaim.Type, institutionClaim.Value));
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                context.ReplacePrincipal(new ClaimsPrincipal(identity));
                context.ShouldRenew = true;
            }
        }
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Admin", policy => policy.RequireRole(nameof(UserRole.Admin)));
    options.AddPolicy("Gestor", policy => policy.RequireRole(nameof(UserRole.Gestor)));
    options.AddPolicy("Gestao", policy => policy.RequireRole(nameof(UserRole.Admin), nameof(UserRole.Gestor)));
    options.AddPolicy("Professor", policy => policy.RequireRole(nameof(UserRole.Professor)));
    options.AddPolicy("Aluno", policy => policy.RequireRole(nameof(UserRole.Aluno)));
    options.AddPolicy("Docencia", policy => policy.RequireRole(nameof(UserRole.Admin), nameof(UserRole.Gestor), nameof(UserRole.Professor)));
    options.AddPolicy("AtribuirAluno", policy => policy.RequireRole(nameof(UserRole.Admin), nameof(UserRole.Gestor), nameof(UserRole.Professor)));
});
builder.Services.AddCascadingAuthenticationState();

// ───────────── Limite de tentativas nas rotas públicas de autenticação ─────────────
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("public-auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

// ───────────── Banco de dados ─────────────
// A fábrica cria contextos curtos (um por operação) para o painel Blazor; a API recebe um contexto por requisição.
// ALTERADO (segurança): a senha do banco NÃO fica mais no código nem no appsettings.json. Antes havia um valor padrão com
// senha aqui. Agora a conexão é obrigatória e vem de fora: em desenvolvimento por "dotnet user-secrets", em produção por
// variável de ambiente (ConnectionStrings__DefaultConnection) ou cofre de segredos.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection não configurada. Em desenvolvimento rode, dentro da pasta EduAssess: " +
        "dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"Host=localhost;Port=5432;Database=eduassess;Username=postgres;Password=SUA_SENHA\". " +
        "Em produção use a variável de ambiente ConnectionStrings__DefaultConnection.");
// ALTERADO: a fábrica agora tem escopo (um por circuito/requisição) para que cada contexto receba o IAuditActorAccessor
// do próprio circuito, e o interceptor de auditoria saiba QUEM está salvando. Era Singleton.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditActorAccessor, AuditActorAccessor>();
builder.Services.AddDbContextFactory<AppDbContext>(
    options => options.UseNpgsql(connectionString).AddInterceptors(AuditSaveChangesInterceptor.Instance),
    ServiceLifetime.Scoped);
builder.Services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());

// ───────────── Aplicação ─────────────
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddScoped<UiSession>();
builder.Services.AddScoped<AcademicService>();
builder.Services.AddScoped<AccountRegistrationService>();
builder.Services.AddScoped<AccountProfileService>();
builder.Services.AddScoped<ContactService>();

//Services
builder.Services.AddScoped<INotaService, NotaService>();
builder.Services.AddScoped<ICursoService, CursoService>();
builder.Services.AddScoped<IDisciplinaService, DisciplinaService>();
builder.Services.AddScoped<IMatriculaService, MatriculaService>();
builder.Services.AddScoped<IUnidadeService, UnidadeService>();
builder.Services.AddScoped<IInstituicaoService, InstituicaoService>();
builder.Services.AddScoped<IUsuarioInstituicaoService, UsuarioInstituicaoService>();
builder.Services.AddScoped<ITurmaService, TurmaService>();
builder.Services.AddScoped<AuditoriaService>();   // NOVO: histórico de atividades (somente leitura)
builder.Services.AddScoped<AuditoriaWebService>();
builder.Services.AddScoped<PracticeResultService>();
builder.Services.AddScoped<StudentImportService>();   // NOVO: importação de alunos por CSV (tela /alunos/importar e API /importacao/alunos)

// NOVO: integração LTI 1.3 (Moodle). Desligada por padrão (Lti:Enabled = false): nesse caso nada abaixo é criado
// e as rotas /lti/* respondem 404. Veja a seção Lti do appsettings.json e o README.
var ltiOptions = builder.Configuration.GetSection("Lti").Get<LtiOptions>() ?? new LtiOptions();
builder.Services.AddSingleton(ltiOptions);
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient("lti", client => client.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddSingleton<LtiService>();
if (ltiOptions.Enabled)
    builder.Services.AddSingleton(sp => LtiKeyStore.Create(ltiOptions, sp.GetRequiredService<IHostEnvironment>(), bootLogger));

// ALTERADO (questões com IA): o IaQuestaoService nunca tinha sido registrado, então qualquer
// rota que pedisse IIaQuestaoService falharia. AddHttpClient entrega um HttpClient já gerenciado
// para ele; o timeout evita travar o painel se o Gemini demorar demais.
builder.Services.AddHttpClient<IIaQuestaoService, IaQuestaoService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

// NOVO: serviços usados pelas telas Blazor (banco de questões do professor e prática do aluno)
// e armazenamento das fotos de perfil (com compressão).
builder.Services.AddScoped<QuestaoWebService>();
builder.Services.AddScoped<AvaliacaoWebService>();
builder.Services.AddScoped<InstitutionWebService>();   // NOVO: tela "Instituição e unidades" (reaproveita as regras da API)   // provas e simulados (cartões de avaliações)
builder.Services.AddSingleton<ImageStorageService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Insira o token JWT abaixo:"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(connectionString).AddInterceptors(AuditSaveChangesInterceptor.Instance);
});

var app = builder.Build();


app.UseHttpsRedirection();
app.UseStaticFiles();

// Pega o modo de execução (App, ApiOnly, Full)
var appMode = builder.Configuration.GetValue<string>("APP_MODE") ?? "Full";

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture("pt-BR")
    .AddSupportedCultures("pt-BR")
    .AddSupportedUICultures("pt-BR"));

app.UseStaticFiles();

if (appMode != "App")
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.RoutePrefix = "swagger";
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
    });
}

// Páginas 404 do painel (a API continua respondendo com status puro).
app.UseWhen(context => !ApiPaths.IsApi(context.Request.Path) && appMode != "ApiOnly",
    branch => branch.UseStatusCodePagesWithReExecute("/nao-encontrado"));

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.UseAntiforgery();

app.MapControllers();

app.AuthRoutes();
app.CursosRoutes();
app.MatriculaRoutes();
app.TurmaRoutes();
app.DisciplinaRoutes();
app.NotaRoutes();
app.QuestaoRoutes();   // ALTERADO: faltava esta linha, por isso as rotas /questoes/* nem existiam.

// NOVO (Global): Instituição, Unidades (prédios) e vínculo usuário x instituição/unidade.
// Rotas criadas pela equipe e integradas aqui; veja os comentários em cada arquivo de rota.
app.InstituicaoRoutes();
app.UnidadeRoutes();
app.UsuarioInstituicaoRoutes();
app.AuditoriaRoutes();   // NOVO: GET /auditoria (somente leitura)
app.ImportRoutes();      // NOVO: POST /importacao/alunos (CSV)
app.LtiRoutes();         // NOVO: /lti/login, /lti/launch, /lti/jwks, /lti/config (404 se Lti:Enabled = false)

if (appMode != "ApiOnly")
{
    app.UiAuthRoutes();

    // NOVO: planilha modelo da importação de alunos (só gestão). BOM no início para o Excel abrir os acentos corretamente.
    app.MapGet("/ui/modelo-importacao-alunos.csv", () =>
            Results.File(new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(StudentImportService.TemplateCsv())).ToArray(),
                "text/csv; charset=utf-8", "modelo-importacao-alunos.csv"))
        .RequireAuthorization("Gestao");

    // NOVO: devolve a foto de perfil. Exige login (as fotos não ficam em pasta pública).
    // A URL sempre leva ?v=<versão>, então o navegador pode guardar a imagem "para sempre"
    // e só baixa de novo quando a pessoa troca de foto.
    app.MapGet("/ui/avatar/{id:guid}", (Guid id, string? t, ImageStorageService images, HttpContext http) =>
    {
        var path = string.Equals(t, "full", StringComparison.OrdinalIgnoreCase)
            ? images.FullPath(id)
            : images.ThumbPath(id);

        if (!File.Exists(path))
            return Results.NotFound();

        http.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        return Results.File(path, "image/webp");
    })
    .RequireAuthorization();

    // NOVO: logotipo da instituição (exige login; a URL leva ?v=<versão> para o navegador atualizar o cache).
    app.MapGet("/ui/instituicao-logo/{id:guid}", (Guid id, ImageStorageService images, HttpContext http) =>
    {
        var path = images.LogoPath(id);
        if (!File.Exists(path))
            return Results.NotFound();

        http.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        return Results.File(path, "image/webp");
    })
    .RequireAuthorization();

    // Logotipo próprio da unidade. A imagem é armazenada fora de wwwroot e só é entregue a
    // pessoas vinculadas à instituição da unidade (ou ao Admin da plataforma).
    app.MapGet("/ui/unidade-logo/{id:guid}", async (Guid id, ImageStorageService images,
        IDbContextFactory<AppDbContext> dbFactory, HttpContext http) =>
    {
        if (!http.User.IsInRole(nameof(UserRole.Admin)))
        {
            var userId = Guid.TryParse(http.User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsedUser)
                ? parsedUser : Guid.Empty;
            await using var db = await dbFactory.CreateDbContextAsync();
            var unitInstitutionId = await db.Unidades.AsNoTracking()
                .Where(u => u.Id == id && u.Instituicao!.Ativa)
                .Select(u => (Guid?)u.InstituicaoId).FirstOrDefaultAsync();
            if (unitInstitutionId is null) return Results.NotFound();
            var belongsToUser = await db.UsuariosInstituicoes.AnyAsync(ui =>
                ui.UsuarioId == userId && ui.Ativa && ui.InstituicaoId == unitInstitutionId.Value && ui.Instituicao!.Ativa);
            if (!belongsToUser) return Results.NotFound();
        }

        var path = images.UnitLogoPath(id);
        if (!File.Exists(path)) return Results.NotFound();
        http.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        return Results.File(path, "image/webp");
    }).RequireAuthorization();

    // ALTERADO: antes havia aqui um MapGet("/") que redirecionava para /login. Foi retirado:
    // agora a própria página de login atende "/" (veja @page "/" em Login.razor). Assim abrir o
    // site já mostra o login direto, sem depender de redirecionamento nem de cache do navegador.

    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();
}

await DatabaseInitializer.InitializeAsync(app.Services);

app.Run();

/// <summary>Prefixos das rotas da API (respondem 401/403/404 em vez de páginas HTML).</summary>
static class ApiPaths
{
    private static readonly string[] Prefixes =
        ["/auth", "/auditoria", "/importacao", "/cursos", "/turmas", "/matricula", "/disciplina", "/notas", "/questoes", "/instituicoes", "/unidades", "/usuario-instituicao", "/swagger"];

    // Só conta como API quando há um subcaminho (ex.: /cursos/list). Os caminhos exatos /cursos, /turmas e /notas
    // são páginas do painel.
    public static bool IsApi(PathString path) =>
        Prefixes.Any(prefix => (path.Value ?? "").StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase));
}