using System.Security.Claims;
using GestorContactos.Models;
using GestorContactos.Services;
using GestorContactos.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestorContactos.Controllers;

[Authorize]
public class ContactsController(
    IContactService contactService,
    IFileStorageService fileStorageService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        string? query,
        ContactType? tipo,
        CancellationToken cancellationToken)
    {
        var contacts = await contactService.SearchAsync(query, tipo, cancellationToken);
        var model = new ContactListFilterViewModel
        {
            Query = query,
            Tipo = tipo,
            Contacts = contacts.ToList()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var contact = await contactService.GetByIdAsync(id, cancellationToken);
        return contact is null ? NotFound() : View(contact);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(CreateEmptyFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ContactFormViewModel model,
        CancellationToken cancellationToken)
    {
        EnsureFormCollections(model);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdClaim, out var userId))
        {
            return Forbid();
        }

        var result = await contactService.CreateAsync(model, userId, cancellationToken);
        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            return View(model);
        }

        TempData["Success"] = "El contacto se creó correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var contact = await contactService.GetByIdAsync(id, cancellationToken);
        if (contact is null)
        {
            return NotFound();
        }

        var model = new ContactFormViewModel
        {
            Id = contact.Id,
            Nombres = contact.Nombres,
            Apellidos = contact.Apellidos,
            Dni = contact.Dni,
            Tipo = contact.Tipo,
            FotoActualFileName = contact.FotoFileName,
            Phones = contact.Phones
                .Select(phone => new ContactPhoneInputViewModel
                {
                    Numero = phone.Numero,
                    Etiqueta = phone.Etiqueta
                })
                .ToList(),
            Emails = contact.Emails
                .Select(email => new ContactEmailInputViewModel
                {
                    Correo = email.Correo,
                    Etiqueta = email.Etiqueta
                })
                .ToList()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        ContactFormViewModel model,
        CancellationToken cancellationToken)
    {
        EnsureFormCollections(model);
        if (!ModelState.IsValid)
        {
            if (!await RestoreCurrentPhotoAsync(id, model, cancellationToken))
            {
                return NotFound();
            }

            return View(model);
        }

        var result = await contactService.UpdateAsync(id, model, cancellationToken);
        if (result.NotFound)
        {
            return NotFound();
        }

        if (!result.Succeeded)
        {
            AddServiceErrors(result);
            if (!await RestoreCurrentPhotoAsync(id, model, cancellationToken))
            {
                return NotFound();
            }

            return View(model);
        }

        TempData["Success"] = "El contacto se actualizó correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await contactService.DeleteAsync(id, cancellationToken);
        if (result.NotFound)
        {
            return NotFound();
        }

        TempData["Success"] = "El contacto se eliminó correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Photo(int id, CancellationToken cancellationToken)
    {
        var contact = await contactService.GetByIdAsync(id, cancellationToken);
        if (contact?.FotoFileName is not { Length: > 0 } fileName)
        {
            return NotFound();
        }

        var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null
        };
        if (contentType is null)
        {
            return NotFound();
        }

        Stream stream;
        try
        {
            stream = await fileStorageService.OpenReadAsync(fileName, cancellationToken);
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }
        catch (DirectoryNotFoundException)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "private, no-store";
        return File(stream, contentType);
    }

    private static ContactFormViewModel CreateEmptyFormModel()
    {
        return new ContactFormViewModel
        {
            Phones = [new ContactPhoneInputViewModel()],
            Emails = [new ContactEmailInputViewModel()]
        };
    }

    private static void EnsureFormCollections(ContactFormViewModel model)
    {
        model.Phones ??= [];
        model.Emails ??= [];
    }

    private void AddServiceErrors(ContactOperationResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error);
        }
    }

    private async Task<bool> RestoreCurrentPhotoAsync(
        int id,
        ContactFormViewModel model,
        CancellationToken cancellationToken)
    {
        var contact = await contactService.GetByIdAsync(id, cancellationToken);
        if (contact is null)
        {
            return false;
        }

        model.FotoActualFileName = contact.FotoFileName;
        return true;
    }
}
