using DotNetEnv;
using GestorContactos.Data;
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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
