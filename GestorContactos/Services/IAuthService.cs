using GestorContactos.Models;

namespace GestorContactos.Services;

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(string? nombre, string? email, string? password);
    Task<AuthResult> LoginAsync(string? email, string? password);
}

public sealed record AuthResult(User? User, string? Error)
{
    public bool Succeeded => User is not null;

    public static AuthResult Success(User user) => new(user, null);

    public static AuthResult Failure(string error) => new(null, error);
}
