namespace GestorContactos.Models;

public class ContactPhone
{
    public int Id { get; set; }
    public int ContactId { get; set; }
    public required string Numero { get; set; }
    public required string Etiqueta { get; set; }
    public Contact? Contact { get; set; }
}
