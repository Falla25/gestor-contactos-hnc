using System.ComponentModel.DataAnnotations;
using GestorContactos.Data;
using GestorContactos.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GestorContactos.Services;

public sealed class AuthService(
    AppDbContext dbContext,
    IPasswordHasher<User> passwordHasher) : IAuthService
{
    public async Task<AuthResult> RegisterAsync(
        string? nombre,
        string? email,
        string? password)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            return AuthResult.Failure("El nombre es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return AuthResult.Failure("El correo electrónico es obligatorio.");
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (!new EmailAddressAttribute().IsValid(normalizedEmail))
        {
            return AuthResult.Failure("Ingresa un correo electrónico válido.");
        }

        if (string.IsNullOrEmpty(password) || password.Length < 8)
        {
            return AuthResult.Failure("La contraseña debe tener al menos 8 caracteres.");
        }

        var emailExists = await dbContext.Users
            .AnyAsync(user => user.Email.ToLower() == normalizedEmail);
        if (emailExists)
        {
            return AuthResult.Failure("Ya existe una cuenta con ese correo electrónico.");
        }

        var user = new User
        {
            Nombre = nombre.Trim(),
            Email = normalizedEmail,
            PasswordHash = string.Empty,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = passwordHasher.HashPassword(user, password);

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        return AuthResult.Success(user);
    }

    public async Task<AuthResult> LoginAsync(string? email, string? password)
    {
        const string invalidCredentialsMessage = "Credenciales inválidas";
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            return AuthResult.Failure(invalidCredentialsMessage);
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await dbContext.Users
            .FirstOrDefaultAsync(candidate => candidate.Email.ToLower() == normalizedEmail);
        if (user is null
            || passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password)
                == PasswordVerificationResult.Failed)
        {
            return AuthResult.Failure(invalidCredentialsMessage);
        }

        return AuthResult.Success(user);
    }
}
