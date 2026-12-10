namespace GestorContactos.Models;

public class ContactEmail
{
    public int Id { get; set; }
    public int ContactId { get; set; }
    public required string Correo { get; set; }
    public required string Etiqueta { get; set; }
    public Contact? Contact { get; set; }
}
