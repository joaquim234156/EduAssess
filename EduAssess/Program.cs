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
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Segredos por arquivo usam o nome do arquivo como chave e "__" no lugar de ":".
// O diretório padrão é /run/secrets; SECRETS_DIR permite sobrescrevê-lo.
var secretsDir = builder.Configuration["SECRETS_DIR"] ?? "/run/secrets";
if (Directory.Exists(secretsDir))
    builder.Configuration.AddKeyPerFile(secretsDir, optional: true);

var bootLogger = LoggerFactory.Create(l => l.AddConsole()).CreateLogger("Startup");
var jwtSecret = JwtSecretResolver.Resolve(builder.Configuration, builder.Environment, bootLogger);
builder.Configuration["JwtSettings:Secret"] = jwtSecret;

// CPF e telefone exigem Pii:EncryptionKey e Pii:IndexKey em produção.
PiiKeyResolver.Resolve(builder.Configuration, builder.Environment, bootLogger);

// Storage:DataPath define o volume usado por uploads e chaves de proteção de dados.
var dataRoot = builder.Configuration["Storage:DataPath"];
if (string.IsNullOrWhiteSpace(dataRoot))
{
    var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    dataRoot = Path.Combine(string.IsNullOrWhiteSpace(localData) ? AppContext.BaseDirectory : localData, "EduAssess");
}
builder.Configuration["Storage:DataPath"] = dataRoot;

// As chaves persistentes evitam invalidação de sessões durante reinícios e compartilhamento entre servidores.
var keysPath = builder.Configuration["DataProtection:KeysPath"] ?? Path.Combine(dataRoot, "keys");
Directory.CreateDirectory(keysPath);
builder.Services.AddDataProtection().SetApplicationName("EduAssess").PersistKeysToFileSystem(new DirectoryInfo(keysPath));

// Quando estiver atrás de proxy, configure proxies ou redes conhecidas para preservar IP e HTTPS reais.
var proxyEnabled = builder.Configuration.GetValue("Proxy:Enabled", false);
if (proxyEnabled)
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.KnownProxies.Clear();
        o.KnownNetworks.Clear();
        var proxies = (builder.Configuration["Proxy:KnownProxies"] ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var networks = (builder.Configuration["Proxy:KnownNetworks"] ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var p in proxies) o.KnownProxies.Add(IPAddress.Parse(p));
        foreach (var n in networks)
        {
            var parts = n.Split('/');
            o.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(IPAddress.Parse(parts[0]), int.Parse(parts[1])));
        }
        if (proxies.Length == 0 && networks.Length == 0)
            bootLogger.LogWarning("Proxy:Enabled=true sem Proxy:KnownProxies/KnownNetworks: qualquer origem pode informar o IP do visitante.");
    });
}

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new DateOnlyPtBrJsonConverter());
});

// O painel usa cookie e a API usa JWT; o esquema seleciona o método pelo cabeçalho Authorization.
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
    // Em produção, HTTPS é obrigatório. Security:AllowInsecureCookies só deve ser usado em ambiente local.
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() || builder.Configuration.GetValue("Security:AllowInsecureCookies", false)
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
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
                // Preserve a instituição selecionada ao atualizar os claims da sessão.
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

// A conexão é obrigatória e deve vir de user-secrets ou de variáveis de ambiente em produção.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection não configurada. Em desenvolvimento rode, dentro da pasta EduAssess: " +
        "dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"Host=localhost;Port=5432;Database=eduassess;Username=postgres;Password=SUA_SENHA\". " +
        "Em produção use a variável de ambiente ConnectionStrings__DefaultConnection.");
// Contextos com escopo preservam o ator da requisição/circuito no interceptor de auditoria.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditActorAccessor, AuditActorAccessor>();
builder.Services.AddDbContextFactory<AppDbContext>(
    options => options.UseNpgsql(connectionString).AddInterceptors(AuditSaveChangesInterceptor.Instance),
    ServiceLifetime.Scoped);
builder.Services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddScoped<UiSession>();
builder.Services.AddScoped<AcademicService>();
builder.Services.AddScoped<AccountRegistrationService>();
builder.Services.AddScoped<AccountProfileService>();
builder.Services.AddScoped<ContactService>();

builder.Services.AddScoped<INotaService, NotaService>();
builder.Services.AddScoped<ICursoService, CursoService>();
builder.Services.AddScoped<IDisciplinaService, DisciplinaService>();
builder.Services.AddScoped<IMatriculaService, MatriculaService>();
builder.Services.AddScoped<IUnidadeService, UnidadeService>();
builder.Services.AddScoped<IInstituicaoService, InstituicaoService>();
builder.Services.AddScoped<IUsuarioInstituicaoService, UsuarioInstituicaoService>();
builder.Services.AddScoped<ITurmaService, TurmaService>();
builder.Services.AddScoped<AuditoriaService>();
builder.Services.AddScoped<AuditoriaWebService>();
builder.Services.AddScoped<PracticeResultService>();
builder.Services.AddScoped<PersonalDataService>();
builder.Services.AddScoped<StudentImportService>();

// A integração LTI só cria suas dependências e rotas quando Lti:Enabled=true.
var ltiOptions = builder.Configuration.GetSection("Lti").Get<LtiOptions>() ?? new LtiOptions();
builder.Services.AddSingleton(ltiOptions);
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient("lti", client => client.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddSingleton<LtiService>();
if (ltiOptions.Enabled)
    builder.Services.AddSingleton(sp => LtiKeyStore.Create(ltiOptions, sp.GetRequiredService<IHostEnvironment>(), bootLogger));

// Limita a espera da API de IA para não bloquear indefinidamente o painel.
builder.Services.AddHttpClient<IIaQuestaoService, IaQuestaoService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddScoped<QuestaoWebService>();
builder.Services.AddScoped<AvaliacaoWebService>();
builder.Services.AddScoped<InstitutionWebService>();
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

// Com proxy reverso, os cabeçalhos encaminhados devem ser processados antes das outras etapas.
if (proxyEnabled) app.UseForwardedHeaders();

// O healthcheck permanece acessível por HTTP para monitores e balanceadores.
app.UseWhen(c => !c.Request.Path.StartsWithSegments("/health"), branch => branch.UseHttpsRedirection());
app.UseStaticFiles();

var appMode = builder.Configuration.GetValue<string>("APP_MODE") ?? "Full";

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture("pt-BR")
    .AddSupportedCultures("pt-BR")
    .AddSupportedUICultures("pt-BR"));

app.UseStaticFiles();

// Em produção, o Swagger só é aberto quando Swagger:Enabled=true.
if (appMode != "App" && (app.Environment.IsDevelopment() || builder.Configuration.GetValue("Swagger:Enabled", false)))
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.RoutePrefix = "swagger";
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
    });
}

// Rotas HTML retornam página 404; rotas da API preservam status HTTP puro.
app.UseWhen(context => !ApiPaths.IsApi(context.Request.Path) && appMode != "ApiOnly",
    branch => branch.UseStatusCodePagesWithReExecute("/nao-encontrado"));

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.UseAntiforgery();

app.MapControllers();

// Healthcheck retorna 200 com banco acessível e 503 em caso de falha, sem expor detalhes.
app.MapGet("/health", async (IDbContextFactory<AppDbContext> dbFactory, CancellationToken ct) =>
{
    try
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "ok" }) : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception)
    {
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
}).AllowAnonymous();

app.AuthRoutes();
app.CursosRoutes();
app.MatriculaRoutes();
app.TurmaRoutes();
app.DisciplinaRoutes();
app.NotaRoutes();
app.QuestaoRoutes();

// Rotas globais de instituições, unidades e vínculos.
app.InstituicaoRoutes();
app.UnidadeRoutes();
app.UsuarioInstituicaoRoutes();
app.AuditoriaRoutes();
app.ImportRoutes();
app.LtiRoutes();

if (appMode != "ApiOnly")
{
    app.UiAuthRoutes();
    app.PersonalDataRoutes();

    // Adiciona BOM para que a planilha CSV preserve os acentos no Excel.
    app.MapGet("/ui/modelo-importacao-alunos.csv", () =>
            Results.File(new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(StudentImportService.TemplateCsv())).ToArray(),
                "text/csv; charset=utf-8", "modelo-importacao-alunos.csv"))
        .RequireAuthorization("Gestao");

    // Fotos ficam fora da pasta pública e têm cache de longa duração por versão.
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

    app.MapGet("/ui/instituicao-logo/{id:guid}", (Guid id, ImageStorageService images, HttpContext http) =>
    {
        var path = images.LogoPath(id);
        if (!File.Exists(path))
            return Results.NotFound();

        http.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        return Results.File(path, "image/webp");
    })
    .RequireAuthorization();

    // A unidade só entrega o logotipo a usuários vinculados à instituição ou ao Admin.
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

    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();
}

await DatabaseInitializer.InitializeAsync(app.Services);

app.Run();

/// <summary>Prefixos das rotas da API (respondem 401/403/404 em vez de páginas HTML).</summary>
static class ApiPaths
{
    private static readonly string[] Prefixes =
        ["/auth", "/auditoria", "/importacao", "/health", "/cursos", "/turmas", "/matricula", "/disciplina", "/notas", "/questoes", "/instituicoes", "/unidades", "/usuario-instituicao", "/swagger"];

    // /cursos é uma página; /cursos/list é uma rota da API.
    public static bool IsApi(PathString path) =>
        Prefixes.Any(prefix => (path.Value ?? "").StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase));
}