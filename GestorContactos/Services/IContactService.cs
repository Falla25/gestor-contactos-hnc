using GestorContactos.Models;
using GestorContactos.ViewModels;

namespace GestorContactos.Services;

public interface IContactService
{
    Task<IReadOnlyList<Contact>> SearchAsync(
        string? query,
        ContactType? tipo,
        CancellationToken cancellationToken = default);

    Task<Contact?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ContactOperationResult> CreateAsync(
        ContactFormViewModel model,
        int userId,
        CancellationToken cancellationToken = default);

    Task<ContactOperationResult> UpdateAsync(
        int id,
        ContactFormViewModel model,
        CancellationToken cancellationToken = default);

    Task<ContactOperationResult> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
}

public sealed record ContactOperationResult(
    bool Succeeded,
    bool NotFound,
    Contact? Contact,
    IReadOnlyList<string> Errors)
{
    public static ContactOperationResult Success(Contact? contact = null) =>
        new(true, false, contact, []);

    public static ContactOperationResult ValidationFailure(IEnumerable<string> errors) =>
        new(false, false, null, errors.ToArray());

    public static ContactOperationResult Missing() =>
        new(false, true, null, ["No se encontró el contacto solicitado."]);
}
