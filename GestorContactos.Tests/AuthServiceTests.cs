using GestorContactos.Models;
using GestorContactos.Services;
using GestorContactos.Tests.Support;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GestorContactos.Tests;

public class AuthServiceTests
{
    [Fact]
    public async Task RegisterAsync_HashesPasswordAndRejectsDuplicateEmailIgnoringCase()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var passwordHasher = new PasswordHasher<User>();
        var service = new AuthService(database.Context, passwordHasher);

        var registration = await service.RegisterAsync(
            "  Usuario de prueba ",
            " Persona@Example.Test ",
            "ClaveSegura123");

        Assert.True(registration.Succeeded);
        Assert.Equal("Usuario de prueba", registration.User!.Nombre);
        Assert.Equal("persona@example.test", registration.User.Email);
        Assert.NotEqual("ClaveSegura123", registration.User.PasswordHash);
        Assert.Equal(
            PasswordVerificationResult.Success,
            passwordHasher.VerifyHashedPassword(
                registration.User,
                registration.User.PasswordHash,
                "ClaveSegura123"));

        var duplicate = await service.RegisterAsync(
            "Otro usuario",
            "PERSONA@EXAMPLE.TEST",
            "OtraClave123");

        Assert.False(duplicate.Succeeded);
        Assert.Single(await database.Context.Users.ToListAsync());
    }

    [Fact]
    public async Task LoginAsync_AcceptsValidCredentials()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new AuthService(database.Context, new PasswordHasher<User>());
        await service.RegisterAsync("Usuario", "usuario@example.test", "ClaveSegura123");

        var result = await service.LoginAsync(" USUARIO@EXAMPLE.TEST ", "ClaveSegura123");

        Assert.True(result.Succeeded);
        Assert.Equal("usuario@example.test", result.User!.Email);
    }

    [Fact]
    public async Task LoginAsync_UsesSameGenericErrorForUnknownEmailAndWrongPassword()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();
        var service = new AuthService(database.Context, new PasswordHasher<User>());
        await service.RegisterAsync("Usuario", "usuario@example.test", "ClaveSegura123");

        var unknownEmail = await service.LoginAsync("desconocido@example.test", "ClaveSegura123");
        var wrongPassword = await service.LoginAsync("usuario@example.test", "OtraClave123");

        Assert.False(unknownEmail.Succeeded);
        Assert.False(wrongPassword.Succeeded);
        Assert.Equal("Credenciales inválidas", unknownEmail.Error);
        Assert.Equal(unknownEmail.Error, wrongPassword.Error);
    }
}
