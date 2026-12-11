using GestorContactos.Models;

namespace GestorContactos.ViewModels;

public sealed class ContactListFilterViewModel
{
    public string? Query { get; set; }
    public ContactType? Tipo { get; set; }
    public List<Contact> Contacts { get; set; } = [];
}
