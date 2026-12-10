using GestorContactos.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GestorContactos.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var serviceProvider = scope.ServiceProvider;
        var dbContext = serviceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();

        if (await dbContext.Users.AnyAsync())
        {
            return;
        }

        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var logger = serviceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(DbSeeder));
        var nombre = configuration["SEED_ADMIN_NAME"];
        var email = configuration["SEED_ADMIN_EMAIL"];
        var password = configuration["SEED_ADMIN_PASSWORD"];

        if (string.IsNullOrWhiteSpace(nombre)
            || string.IsNullOrWhiteSpace(email)
            || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "No se creó el usuario semilla porque falta configurar SEED_ADMIN_NAME, SEED_ADMIN_EMAIL o SEED_ADMIN_PASSWORD.");
            return;
        }

        var user = new User
        {
            Nombre = nombre.Trim(),
            Email = email.Trim(),
            PasswordHash = string.Empty,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();
    }
}
