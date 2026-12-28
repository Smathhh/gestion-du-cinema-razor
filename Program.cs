using CineManager.BackgroundTasks;
using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Services;
using CineManager.Services.IMPL;
using CineManager.Services.Interface;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ===== Base de données =====
var cs = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(cs));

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

// ===== Exports & IA =====
builder.Services.AddScoped<IExportService, ExportService>();
builder.Services.AddScoped<IAffluencePredictionService, AffluencePredictionService>();

var aiBaseUrl = builder.Configuration["Ai:BaseUrl"];
builder.Services.AddHttpClient<ISynopsisGeneratorService, SynopsisGeneratorService>(client =>
{
    if (!string.IsNullOrWhiteSpace(aiBaseUrl))
        client.BaseAddress = new Uri(aiBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
});

// ===== Cookie sécurisé =====
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromDays(14);
    o.SlidingExpiration = true;
});

// ===== MVC + Anti-CSRF =====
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

// ===== Compte admin (développement uniquement) =====
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    void Verifier(IdentityResult r)
    {
        if (!r.Succeeded)
            throw new Exception(string.Join(" | ", r.Errors.Select(e => e.Description)));
    }

    foreach (var role in new[] { "Administrateur", "Caissier", "Client" })
        if (!await roles.RoleExistsAsync(role))
            Verifier(await roles.CreateAsync(new IdentityRole(role)));

    var email = app.Configuration["Admin:Email"]
        ?? throw new Exception("Admin:Email manque dans secrets.json");
    var password = app.Configuration["Admin:Password"]
        ?? throw new Exception("Admin:Password manque dans secrets.json");

    var user = await users.FindByEmailAsync(email);
    if (user is null)
    {
        user = new ApplicationUser { UserName = email, Email = email, NomComplet = "Administrateur" };
        Verifier(await users.CreateAsync(user, password));
    }
    else
    {
        user.UserName = email;
        Verifier(await users.UpdateAsync(user));
        var token = await users.GeneratePasswordResetTokenAsync(user);
        Verifier(await users.ResetPasswordAsync(user, token, password));
    }

    Verifier(await users.SetLockoutEndDateAsync(user, null));

    if (!await users.IsInRoleAsync(user, "Administrateur"))
        Verifier(await users.AddToRoleAsync(user, "Administrateur"));

    Console.WriteLine("ADMIN PRÊT : " + email);
}

// ===== Pipeline HTTP =====
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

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
