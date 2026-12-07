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

// NOVO (cofre de segredos por arquivos): lê segredos de uma pasta onde cada ARQUIVO é um segredo. O nome do arquivo é a chave
// (use "__" no lugar de ":", ex.: Pii__EncryptionKey) e o conteúdo é o valor. É o formato dos Docker/Swarm secrets
// (/run/secrets), dos Kubernetes secrets montados como volume e dos cofres que gravam arquivos (Key Vault CSI, Vault Agent).
// Padrão: /run/secrets; outra pasta com a variável SECRETS_DIR. Se a pasta não existir, nada acontece (desenvolvimento).
var secretsDir = builder.Configuration["SECRETS_DIR"] ?? "/run/secrets";
if (Directory.Exists(secretsDir))
    builder.Configuration.AddKeyPerFile(secretsDir, optional: true);

// ───────────── Segredo JWT (nunca versionado) ─────────────
var bootLogger = LoggerFactory.Create(l => l.AddConsole()).CreateLogger("Startup");
var jwtSecret = JwtSecretResolver.Resolve(builder.Configuration, builder.Environment, bootLogger);
builder.Configuration["JwtSettings:Secret"] = jwtSecret;

// NOVO (criptografia em repouso): chaves que protegem CPF e telefone no banco. Produção exige Pii:EncryptionKey e
// Pii:IndexKey (veja PiiKeyResolver). Precisa rodar ANTES de qualquer acesso ao banco.
PiiKeyResolver.Resolve(builder.Configuration, builder.Environment, bootLogger);

// NOVO (produção): pasta de dados da aplicação (fotos, logotipos e chaves de sessão). Antes ficava fixa em
// <LocalApplicationData>/EduAssess; agora pode ser apontada para um volume persistente com Storage:DataPath (ex.: /data).
// Sem configurar, o comportamento é o de antes (e as fotos antigas continuam onde estavam).
var dataRoot = builder.Configuration["Storage:DataPath"];
if (string.IsNullOrWhiteSpace(dataRoot))
{
    var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    dataRoot = Path.Combine(string.IsNullOrWhiteSpace(localData) ? AppContext.BaseDirectory : localData, "EduAssess");
}
builder.Configuration["Storage:DataPath"] = dataRoot;

// NOVO (produção): chaves de proteção de dados do ASP.NET (assinam o cookie de sessão e os tokens antifalsificação).
// Sem persistir essas chaves, TODO deploy/reinício em contêiner desloga todo mundo, e vários servidores não se entendem.
// Ficam em <DataPath>/keys (ou DataProtection:KeysPath). Proteja essa pasta como um segredo (permissão só do usuário da aplicação).
var keysPath = builder.Configuration["DataProtection:KeysPath"] ?? Path.Combine(dataRoot, "keys");
Directory.CreateDirectory(keysPath);
builder.Services.AddDataProtection().SetApplicationName("EduAssess").PersistKeysToFileSystem(new DirectoryInfo(keysPath));

// NOVO (produção): proxy reverso (nginx, Caddy, balanceador). Ligue com Proxy:Enabled=true para a aplicação enxergar o IP e o
// HTTPS reais do visitante (o limite de tentativas de login é por IP; sem isto, atrás de proxy ele vale para TODOS juntos).
// Recomendado informar Proxy:KnownProxies (IPs, separados por vírgula) e/ou Proxy:KnownNetworks (CIDR, ex.: 10.0.0.0/8): só
// esses podem "dizer" qual é o IP do visitante. Se ligar sem lista, confia em qualquer origem (só use se a aplicação NÃO for
// alcançável sem passar pelo proxy).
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
    // ALTERADO (segurança): fora do Desenvolvimento o cookie de sessão é SEMPRE "Secure" (só trafega em HTTPS). Antes era
    // "mesmo do pedido": atrás de um proxy que fala HTTP com a aplicação o cookie saía sem Secure. Para testar uma imagem de
    // produção localmente por http://localhost, defina Security:AllowInsecureCookies=true (NUNCA em servidor real).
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
builder.Services.AddScoped<PersonalDataService>();   // NOVO (LGPD): exportar os próprios dados e anonimizar a conta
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

// NOVO: com proxy reverso, precisa ser o PRIMEIRO da fila (antes do redirecionamento HTTPS, do limite de tentativas e da autenticação).
if (proxyEnabled) app.UseForwardedHeaders();

// ALTERADO: o redirecionamento HTTPS agora ignora /health (monitores e balanceadores chamam por HTTP e tratam o redirecionamento
// como falha). O trecho estava repetido logo abaixo; ficou só este.
app.UseWhen(c => !c.Request.Path.StartsWithSegments("/health"), branch => branch.UseHttpsRedirection());
app.UseStaticFiles();

// Pega o modo de execução (App, ApiOnly, Full)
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

// ALTERADO (segurança): o Swagger só fica ligado em Desenvolvimento. Antes ficava aberto também em produção. Para ligar em
// produção (não recomendado) use Swagger:Enabled=true e proteja /swagger no proxy.
if (appMode != "App" && (app.Environment.IsDevelopment() || builder.Configuration.GetValue("Swagger:Enabled", false)))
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

// NOVO: verificação de saúde para balanceador/monitor. 200 = aplicação no ar e banco acessível; 503 = problema. Sem detalhes na resposta.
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
    app.PersonalDataRoutes();   // NOVO (LGPD): /ui/conta/meus-dados.json e /ui/conta/anonimizar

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
        ["/auth", "/auditoria", "/importacao", "/health", "/cursos", "/turmas", "/matricula", "/disciplina", "/notas", "/questoes", "/instituicoes", "/unidades", "/usuario-instituicao", "/swagger"];

    // Só conta como API quando há um subcaminho (ex.: /cursos/list). Os caminhos exatos /cursos, /turmas e /notas
    // são páginas do painel.
    public static bool IsApi(PathString path) =>
        Prefixes.Any(prefix => (path.Value ?? "").StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase));
}