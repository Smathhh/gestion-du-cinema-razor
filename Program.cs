using CineManager.BackgroundTasks;
using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Services;
using CineManager.Services.IMPL;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// ===== Base de données : PostgreSQL (Supabase/Vercel) ou SQL Server (local) =====
var rawCs = Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Aucune chaîne de connexion configurée.");

static string NormalizePostgresConnectionString(string input)
{
    if (!input.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !input.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        return input;

    var uri = new Uri(input);
    var userInfo = uri.UserInfo.Split(':', 2);
    var user = Uri.UnescapeDataString(userInfo[0]);
    var pass = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";
    var port = uri.Port > 0 ? uri.Port : 5432;
    var db = uri.AbsolutePath.TrimStart('/');
    return $"Host={uri.Host};Port={port};Database={db};Username={user};Password={pass};SSL Mode=Require;Trust Server Certificate=true";
}

var isPostgres = rawCs.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
    || rawCs.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
    || rawCs.Contains("Host=", StringComparison.OrdinalIgnoreCase);

builder.Services.AddDbContext<ApplicationDbContext>(o =>
{
    if (isPostgres)
        o.UseNpgsql(NormalizePostgresConnectionString(rawCs));
    else
        o.UseSqlServer(rawCs);
});

// ===== Proxy / Forwarded Headers (Vercel) =====
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// ===== Session =====
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromMinutes(30);
});

// ===== Identity =====
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    o.Password.RequiredLength = 8;
    o.Password.RequireDigit = true;
    o.Password.RequireUppercase = true;
    o.Password.RequireLowercase = true;
    o.Password.RequireNonAlphanumeric = true;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    o.Lockout.AllowedForNewUsers = true;
    o.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// ===== Exports & IA (BNF10 : timeout strict 5s + fallback) =====
builder.Services.AddScoped<IExportService, ExportService>();
builder.Services.AddScoped<IAffluencePredictionService, AffluencePredictionService>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();

var aiBaseUrl = builder.Configuration["Ai:BaseUrl"];
builder.Services.AddHttpClient<ISynopsisGeneratorService, SynopsisGeneratorService>(client =>
{
    if (!string.IsNullOrWhiteSpace(aiBaseUrl))
        client.BaseAddress = new Uri(aiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddHttpClient<IAiAssistantService, AiAssistantService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(5);
});

// ===== Cookie sécurisé =====
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromDays(14);
    o.SlidingExpiration = true;
});

// ===== MVC + Anti-CSRF global =====
builder.Services.AddControllersWithViews(o =>
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddHttpContextAccessor();

// ===== Services métier =====
builder.Services.AddScoped<ISalleService, SalleService>();
builder.Services.AddScoped<ISeanceService, SeanceService>();
builder.Services.AddScoped<ITarifService, TarifService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IFilmService, FilmService>();
builder.Services.AddScoped<IFilmCatalogService, FilmCatalogService>();
builder.Services.AddScoped<IAfficheService, AfficheService>();
builder.Services.AddScoped<IEvenementService, EvenementService>();
builder.Services.AddScoped<ISeatService, SeatService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<ICashierService, CashierService>();
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<ITicketValidationService, TicketValidationService>();
builder.Services.AddScoped<ITicketMailer, TicketMailer>();
builder.Services.AddScoped<IEmailService, NullEmailService>();
builder.Services.AddScoped<IQrCodeService, QrCodeService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IFileValidator, FileValidator>();
builder.Services.AddScoped<IFileUploadService, FileUploadService>();

// ===== Tâche de fond : libération des sièges expirés =====
builder.Services.AddHostedService<LiberationSiegesService>();

var app = builder.Build();

// ===== Migrations automatiques + Data Seeding sécurisé =====
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    try
    {
        await DbSeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Erreur lors de l'initialisation de la base de données (migrations/seeding).");
    }
}

// ===== Pipeline HTTP =====
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseHttpsRedirection();
}

app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute("areas", "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

app.Run();
