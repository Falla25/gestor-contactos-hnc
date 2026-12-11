using Microsoft.AspNetCore.Http;

namespace GestorContactos.Services;

public interface IFileStorageService
{
    Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);
    Task<Stream> OpenReadAsync(string fileName, CancellationToken cancellationToken = default);
    Task DeleteAsync(string? fileName, CancellationToken cancellationToken = default);
}
