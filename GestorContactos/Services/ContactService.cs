using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using GestorContactos.Data;
using GestorContactos.Models;
using GestorContactos.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace GestorContactos.Services;

public sealed class ContactService(
    AppDbContext dbContext,
    IFileStorageService fileStorageService) : IContactService
{
    private static readonly Regex DniPattern = new(
        @"\A[0-9]{8}\z",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex MobilePhonePattern = new(
        @"\A9[0-9]{8}\z",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex LandlinePhonePattern = new(
        @"\A0[0-9]{7,8}\z",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly HashSet<string> PhoneLabels =
        new(["Móvil", "Trabajo", "Casa"], StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> EmailLabels =
        new(["Personal", "Corporativo"], StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<Contact>> SearchAsync(
        string? query,
        ContactType? tipo,
        CancellationToken cancellationToken = default)
    {
        var contacts = dbContext.Contacts
            .AsNoTracking()
            .Include(contact => contact.Phones)
            .Include(contact => contact.Emails)
            .AsQueryable();

        if (tipo.HasValue)
        {
            contacts = contacts.Where(contact => contact.Tipo == tipo.Value);
        }

        var searchTerm = query?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(searchTerm))
        {
            contacts = contacts.Where(contact =>
                contact.Nombres.ToLower().Contains(searchTerm)
                || contact.Apellidos.ToLower().Contains(searchTerm)
                || contact.Dni.Contains(searchTerm)
                || contact.Phones.Any(phone => phone.Numero.ToLower().Contains(searchTerm))
                || contact.Emails.Any(email => email.Correo.ToLower().Contains(searchTerm)));
        }

        return await contacts
            .OrderBy(contact => contact.Apellidos)
            .ThenBy(contact => contact.Nombres)
            .ToListAsync(cancellationToken);
    }

    public Task<Contact?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Contacts
            .Include(contact => contact.Phones)
            .Include(contact => contact.Emails)
            .FirstOrDefaultAsync(contact => contact.Id == id, cancellationToken);
    }

    public async Task<ContactOperationResult> CreateAsync(
        ContactFormViewModel model,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeAndValidate(model);
        if (normalized.Errors.Count > 0)
        {
            return ContactOperationResult.ValidationFailure(normalized.Errors);
        }

        if (!await dbContext.Users.AnyAsync(user => user.Id == userId, cancellationToken))
        {
            return ContactOperationResult.ValidationFailure(
                ["No se encontró el usuario que registra el contacto."]);
        }

        if (await dbContext.Contacts.AnyAsync(
                contact => contact.Dni == normalized.Dni,
                cancellationToken))
        {
            return ContactOperationResult.ValidationFailure(
                ["Ya existe un contacto con ese DNI."]);
        }

        string? newPhotoFileName = null;
        if (HasPhoto(model.Foto))
        {
            try
            {
                newPhotoFileName = await fileStorageService.SaveAsync(
                    model.Foto!,
                    cancellationToken);
            }
            catch (InvalidDataException exception)
            {
                return ContactOperationResult.ValidationFailure([exception.Message]);
            }
        }

        var contact = new Contact
        {
            Nombres = normalized.Nombres,
            Apellidos = normalized.Apellidos,
            Dni = normalized.Dni,
            Tipo = model.Tipo,
            FotoFileName = newPhotoFileName,
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow,
            Phones = normalized.Phones,
            Emails = normalized.Emails
        };

        dbContext.Contacts.Add(contact);
        var saved = false;
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            saved = true;
        }
        finally
        {
            if (!saved && newPhotoFileName is not null)
            {
                await fileStorageService.DeleteAsync(newPhotoFileName, cancellationToken);
            }
        }

        return ContactOperationResult.Success(contact);
    }

    public async Task<ContactOperationResult> UpdateAsync(
        int id,
        ContactFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var contact = await dbContext.Contacts
            .Include(existing => existing.Phones)
            .Include(existing => existing.Emails)
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);
        if (contact is null)
        {
            return ContactOperationResult.Missing();
        }

        var normalized = NormalizeAndValidate(model);
        if (normalized.Errors.Count > 0)
        {
            return ContactOperationResult.ValidationFailure(normalized.Errors);
        }

        if (await dbContext.Contacts.AnyAsync(
                existing => existing.Id != id && existing.Dni == normalized.Dni,
                cancellationToken))
        {
            return ContactOperationResult.ValidationFailure(
                ["Ya existe un contacto con ese DNI."]);
        }

        string? newPhotoFileName = null;
        if (HasPhoto(model.Foto))
        {
            try
            {
                newPhotoFileName = await fileStorageService.SaveAsync(
                    model.Foto!,
                    cancellationToken);
            }
            catch (InvalidDataException exception)
            {
                return ContactOperationResult.ValidationFailure([exception.Message]);
            }
        }

        var previousPhotoFileName = contact.FotoFileName;
        contact.Nombres = normalized.Nombres;
        contact.Apellidos = normalized.Apellidos;
        contact.Dni = normalized.Dni;
        contact.Tipo = model.Tipo;
        contact.UpdatedAt = DateTime.UtcNow;
        if (newPhotoFileName is not null)
        {
            contact.FotoFileName = newPhotoFileName;
        }

        dbContext.ContactPhones.RemoveRange(contact.Phones);
        contact.Phones.Clear();
        foreach (var phone in normalized.Phones)
        {
            contact.Phones.Add(phone);
        }

        dbContext.ContactEmails.RemoveRange(contact.Emails);
        contact.Emails.Clear();
        foreach (var email in normalized.Emails)
        {
            contact.Emails.Add(email);
        }

        var saved = false;
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            saved = true;
        }
        finally
        {
            if (!saved && newPhotoFileName is not null)
            {
                await fileStorageService.DeleteAsync(newPhotoFileName, cancellationToken);
            }
        }

        if (newPhotoFileName is not null && previousPhotoFileName is not null)
        {
            await fileStorageService.DeleteAsync(previousPhotoFileName, cancellationToken);
        }

        return ContactOperationResult.Success(contact);
    }

    public async Task<ContactOperationResult> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var contact = await dbContext.Contacts
            .FirstOrDefaultAsync(existing => existing.Id == id, cancellationToken);
        if (contact is null)
        {
            return ContactOperationResult.Missing();
        }

        var photoFileName = contact.FotoFileName;
        dbContext.Contacts.Remove(contact);
        await dbContext.SaveChangesAsync(cancellationToken);
        await fileStorageService.DeleteAsync(photoFileName, cancellationToken);

        return ContactOperationResult.Success();
    }

    private static NormalizedContact NormalizeAndValidate(ContactFormViewModel model)
    {
        var errors = new List<string>();
        var nombres = model.Nombres?.Trim() ?? string.Empty;
        var apellidos = model.Apellidos?.Trim() ?? string.Empty;
        var dni = model.Dni?.Trim() ?? string.Empty;

        if (nombres.Length == 0)
        {
            errors.Add("Los nombres son obligatorios.");
        }

        if (apellidos.Length == 0)
        {
            errors.Add("Los apellidos son obligatorios.");
        }

        if (!DniPattern.IsMatch(dni))
        {
            errors.Add("El DNI debe contener exactamente 8 dígitos.");
        }

        if (!Enum.IsDefined(model.Tipo))
        {
            errors.Add("Selecciona un tipo de contacto válido.");
        }

        var phones = NormalizePhones(model.Phones, errors);
        var emails = NormalizeEmails(model.Emails, errors);
        return new NormalizedContact(nombres, apellidos, dni, phones, emails, errors);
    }

    private static List<ContactPhone> NormalizePhones(
        IEnumerable<ContactPhoneInputViewModel>? input,
        ICollection<string> errors)
    {
        var rows = input?.ToList() ?? [];
        if (rows.Count == 0)
        {
            errors.Add("Agrega al menos un teléfono.");
        }

        var phones = new List<ContactPhone>();
        foreach (var row in rows)
        {
            var numero = NormalizePhone(row.Numero);
            var etiqueta = row.Etiqueta?.Trim() ?? string.Empty;

            if (!MobilePhonePattern.IsMatch(numero) && !LandlinePhonePattern.IsMatch(numero))
            {
                errors.Add("Cada teléfono debe ser un celular o teléfono fijo válido de Perú.");
                continue;
            }

            if (!PhoneLabels.Contains(etiqueta))
            {
                errors.Add("Selecciona una etiqueta válida para cada teléfono.");
                continue;
            }

            phones.Add(new ContactPhone
            {
                Numero = numero,
                Etiqueta = PhoneLabels.First(label =>
                    label.Equals(etiqueta, StringComparison.OrdinalIgnoreCase))
            });
        }

        if (phones.Select(phone => phone.Numero).Distinct(StringComparer.Ordinal).Count()
            != phones.Count)
        {
            errors.Add("No se permiten teléfonos duplicados en el mismo contacto.");
        }

        return phones;
    }

    private static List<ContactEmail> NormalizeEmails(
        IEnumerable<ContactEmailInputViewModel>? input,
        ICollection<string> errors)
    {
        var rows = input?.ToList() ?? [];
        if (rows.Count == 0)
        {
            errors.Add("Agrega al menos un correo electrónico.");
        }

        var emails = new List<ContactEmail>();
        foreach (var row in rows)
        {
            var correo = row.Correo?.Trim().ToLowerInvariant() ?? string.Empty;
            var etiqueta = row.Etiqueta?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(correo) || !new EmailAddressAttribute().IsValid(correo))
            {
                errors.Add("Ingresa un correo electrónico válido para cada correo.");
                continue;
            }

            if (!EmailLabels.Contains(etiqueta))
            {
                errors.Add("Selecciona una etiqueta válida para cada correo electrónico.");
                continue;
            }

            emails.Add(new ContactEmail
            {
                Correo = correo,
                Etiqueta = EmailLabels.First(label =>
                    label.Equals(etiqueta, StringComparison.OrdinalIgnoreCase))
            });
        }

        if (emails.Select(email => email.Correo)
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() != emails.Count)
        {
            errors.Add("No se permiten correos duplicados en el mismo contacto.");
        }

        return emails;
    }

    private static string NormalizePhone(string? value)
    {
        return new string((value ?? string.Empty)
            .Where(character => !char.IsWhiteSpace(character) && character != '-')
            .ToArray());
    }

    private static bool HasPhoto(IFormFile? file)
    {
        return file is not null && !string.IsNullOrWhiteSpace(file.FileName);
    }

    private sealed record NormalizedContact(
        string Nombres,
        string Apellidos,
        string Dni,
        List<ContactPhone> Phones,
        List<ContactEmail> Emails,
        List<string> Errors);
}
