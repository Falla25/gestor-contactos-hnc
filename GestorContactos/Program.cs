using DotNetEnv;
using GestorContactos.Data;
using GestorContactos.Models;
using GestorContactos.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var currentDirectory = Directory.GetCurrentDirectory();
var envFilePath = Path.Combine(currentDirectory, ".env");
if (!File.Exists(envFilePath))
{
    var parentDirectory = Directory.GetParent(currentDirectory);
    if (parentDirectory is not null)
    {
        envFilePath = Path.Combine(parentDirectory.FullName, ".env");
    }
}

if (File.Exists(envFilePath))
{
    Env.Load(envFilePath);
}

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
var connectionString = builder.Configuration["CONNECTION_STRING"];
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(string.IsNullOrWhiteSpace(connectionString)
        ? "Data Source=gestor_contactos.db"
        : connectionString));
var cookieName = builder.Configuration["SESSION_COOKIE_NAME"];
var sessionCookieName = string.IsNullOrWhiteSpace(cookieName)
    ? "HncContactos.Auth"
    : cookieName;
var configuredExpirationDays = builder.Configuration["SESSION_EXPIRE_DAYS"];
var sessionExpirationDays = int.TryParse(configuredExpirationDays, out var expirationDays)
    && expirationDays > 0
        ? expirationDays
        : 7;

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.Cookie.Name = sessionCookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromDays(sessionExpirationDays);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
builder.Services.AddScoped<IContactService, ContactService>();

var app = builder.Build();
await DbSeeder.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
