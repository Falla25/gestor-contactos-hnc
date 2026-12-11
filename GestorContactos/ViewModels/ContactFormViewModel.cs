using GestorContactos.Models;
using Microsoft.AspNetCore.Http;

namespace GestorContactos.ViewModels;

public sealed class ContactFormViewModel
{
    public int Id { get; set; }
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Dni { get; set; } = string.Empty;
    public ContactType Tipo { get; set; }
    public IFormFile? Foto { get; set; }
    public string? FotoActualFileName { get; set; }
    public List<ContactPhoneInputViewModel> Phones { get; set; } = [];
    public List<ContactEmailInputViewModel> Emails { get; set; } = [];
}
