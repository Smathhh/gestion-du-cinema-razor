using CineManager.Data;
using CineManager.Models.Entities;
using CineManager.Services.IMPL;
using CineManager.Services.Interface;
using CineManager.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<IFileValidator, FileValidator>();
builder.Services.AddScoped<IFileUploadService, FileUploadService>();
builder.Services.AddScoped<IFilmService, FilmService>();
// ===== Base de données : SQLite (dev) / SQL Server (prod) =====
builder.Services.AddScoped<IFilmCatalogService, FilmCatalogService>();
var cs = builder.Configuration.GetConnectionString("DefaultConnection")!;
var useSqlServer = builder.Configuration.GetValue<bool>("UseSqlServer");
builder.Services.AddDbContext<ApplicationDbContext>(o =>
{
   o.UseSqlServer(cs);
    
});
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    o.Password.RequiredLength = 8;
    o.Password.RequireDigit = true;
    o.Password.RequireUppercase = true;
    o.Password.RequireLowercase = true;
    o.Password.RequireNonAlphanumeric = true;
    o.Lockout.MaxFailedAccessAttempts = 5; // blocage après 5 essais
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    o.Lockout.AllowedForNewUsers = true;
    o.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();
// ===== Cookie sécurisé =====
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromDays(14); // utilisé si "Se souvenir de moi"
    o.SlidingExpiration = true;
});
// ===== MVC + Anti-CSRF global sur tous les POST =====
builder.Services.AddControllersWithViews(o =>
o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddScoped<IAfficheService, AfficheService>();
// ===== Services métier =====

// builder.Services.AddScoped<IAuditService, AuditService>();
// builder.Services.AddScoped<ISalleService, SalleService>();
// builder.Services.AddScoped<ISeanceService, SeanceService>();
// builder.Services.AddHostedService<LiberationSiegesService>();
var app = builder.Build();
// ===== Migrations automatiques + Data Seeding =====
// using (var scope = app.Services.CreateScope())
// {
//     await DbSeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
// }
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
// En-têtes de sécurité
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("areas", "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.Run();
