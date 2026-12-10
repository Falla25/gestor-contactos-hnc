namespace GestorContactos.Models;

public class Contact
{
    public int Id { get; set; }
    public required string Nombres { get; set; }
    public required string Apellidos { get; set; }
    public required string Dni { get; set; }
    public ContactType Tipo { get; set; }
    public string? FotoFileName { get; set; }
    public int CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ICollection<ContactPhone> Phones { get; set; } = new List<ContactPhone>();
    public ICollection<ContactEmail> Emails { get; set; } = new List<ContactEmail>();
}
