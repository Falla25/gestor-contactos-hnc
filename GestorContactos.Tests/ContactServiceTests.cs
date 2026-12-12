using GestorContactos.Models;
using GestorContactos.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace GestorContactos.Tests;

public class ContactServiceTests
{
    [Fact]
    public async Task CreateAsync_NormalizesPhonesAndEmailsAndSavesMultipleValues()
    {
        await using var fixture = await ContactServiceFixture.CreateAsync();
        var userId = await fixture.CreateUserAsync();
        var model = ContactServiceFixture.ValidContact();
        model.Phones =
        [
            new() { Numero = " 912-345-678 ", Etiqueta = "Móvil" },
            new() { Numero = "01 456-7890", Etiqueta = "Trabajo" }
        ];
        model.Emails =
        [
            new() { Correo = "  PERSONA@EXAMPLE.TEST ", Etiqueta = "Personal" },
            new() { Correo = "VENTAS@EXAMPLE.TEST", Etiqueta = "Corporativo" }
        ];

        var result = await fixture.ContactService.CreateAsync(model, userId);

        Assert.True(result.Succeeded);
        var contact = await fixture.Database.Context.Contacts
            .Include(item => item.Phones)
            .Include(item => item.Emails)
            .SingleAsync();
        Assert.Equal(
            ["912345678", "014567890"],
            contact.Phones.OrderBy(phone => phone.Id).Select(phone => phone.Numero).ToArray());
        Assert.Equal(
            ["persona@example.test", "ventas@example.test"],
            contact.Emails.Select(email => email.Correo).ToArray());
    }

    [Fact]
    public async Task CreateAsync_RejectsInvalidAndDuplicateDni()
    {
        await using var fixture = await ContactServiceFixture.CreateAsync();
        var userId = await fixture.CreateUserAsync();

        var invalidDni = ContactServiceFixture.ValidContact(dni: "1234567");
        var invalidResult = await fixture.ContactService.CreateAsync(invalidDni, userId);
        Assert.False(invalidResult.Succeeded);
        Assert.Contains(invalidResult.Errors, error => error.Contains("DNI"));
        Assert.Empty(await fixture.Database.Context.Contacts.ToListAsync());

        var firstResult = await fixture.ContactService.CreateAsync(
            ContactServiceFixture.ValidContact(),
            userId);
        Assert.True(firstResult.Succeeded);

        var duplicateResult = await fixture.ContactService.CreateAsync(
            ContactServiceFixture.ValidContact(nombre: "Otra persona"),
            userId);
        Assert.False(duplicateResult.Succeeded);
        Assert.Contains(duplicateResult.Errors, error => error.Contains("DNI"));
        Assert.Single(await fixture.Database.Context.Contacts.ToListAsync());
    }

    [Fact]
    public async Task UpdateAsync_AllowsOwnDniButRejectsAnotherContactsDni()
    {
        await using var fixture = await ContactServiceFixture.CreateAsync();
        var userId = await fixture.CreateUserAsync();
        var first = await fixture.ContactService.CreateAsync(
            ContactServiceFixture.ValidContact("Primero", "12345678"),
            userId);
        var second = await fixture.ContactService.CreateAsync(
            ContactServiceFixture.ValidContact("Segundo", "87654321"),
            userId);

        var firstId = Assert.IsType<Contact>(first.Contact).Id;
        var secondId = Assert.IsType<Contact>(second.Contact).Id;
        var updateOwnDni = ContactServiceFixture.ValidContact("Primero actualizado", "12345678");
        var ownDniResult = await fixture.ContactService.UpdateAsync(firstId, updateOwnDni);

        Assert.True(ownDniResult.Succeeded);
        Assert.Equal("Primero actualizado", ownDniResult.Contact!.Nombres);

        var otherDniResult = await fixture.ContactService.UpdateAsync(
            firstId,
            ContactServiceFixture.ValidContact("Intento duplicado", "87654321"));

        Assert.False(otherDniResult.Succeeded);
        Assert.Contains(otherDniResult.Errors, error => error.Contains("DNI"));
        Assert.Equal("Segundo", (await fixture.ContactService.GetByIdAsync(secondId))!.Nombres);
    }

    [Theory]
    [InlineData("invalid-phone")]
    [InlineData("duplicate-phone")]
    [InlineData("empty-email")]
    [InlineData("invalid-email")]
    [InlineData("duplicate-email")]
    public async Task CreateAsync_RejectsInvalidPhoneAndEmailValues(string scenario)
    {
        await using var fixture = await ContactServiceFixture.CreateAsync();
        var userId = await fixture.CreateUserAsync();
        var model = ContactServiceFixture.ValidContact();

        switch (scenario)
        {
            case "invalid-phone":
                model.Phones[0].Numero = "12345";
                break;
            case "duplicate-phone":
                model.Phones.Add(new() { Numero = "912-345-678", Etiqueta = "Trabajo" });
                break;
            case "empty-email":
                model.Emails[0].Correo = " ";
                break;
            case "invalid-email":
                model.Emails[0].Correo = "no-es-un-correo";
                break;
            case "duplicate-email":
                model.Emails.Add(new()
                {
                    Correo = " PERSONA@EXAMPLE.TEST ",
                    Etiqueta = "Corporativo"
                });
                break;
        }

        var result = await fixture.ContactService.CreateAsync(model, userId);

        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.Errors);
        Assert.Empty(await fixture.Database.Context.Contacts.ToListAsync());
    }

    [Fact]
    public async Task SearchAsync_FiltersByTextAndEveryContactType()
    {
        await using var fixture = await ContactServiceFixture.CreateAsync();
        var userId = await fixture.CreateUserAsync();
        await CreateSearchContactAsync(fixture, userId, "Carlos Cliente", "11111111",
            ContactType.Cliente, "912111111", "cliente@example.test");
        await CreateSearchContactAsync(fixture, userId, "Ana Proveedor", "22222222",
            ContactType.Proveedor, "014567890", "ventas@example.test");
        await CreateSearchContactAsync(fixture, userId, "Mario Mixto", "33333333",
            ContactType.Ambos, "934567890", "mixto@example.test");

        Assert.Single(await fixture.ContactService.SearchAsync("CARLOS", null));
        Assert.Single(await fixture.ContactService.SearchAsync("22222222", null));
        Assert.Single(await fixture.ContactService.SearchAsync("014567", null));
        Assert.Single(await fixture.ContactService.SearchAsync("MIXTO@EXAMPLE", null));
        Assert.Equal(ContactType.Cliente,
            Assert.Single(await fixture.ContactService.SearchAsync(null, ContactType.Cliente)).Tipo);
        Assert.Equal(ContactType.Proveedor,
            Assert.Single(await fixture.ContactService.SearchAsync(null, ContactType.Proveedor)).Tipo);
        Assert.Equal(ContactType.Ambos,
            Assert.Single(await fixture.ContactService.SearchAsync(null, ContactType.Ambos)).Tipo);
    }

    [Fact]
    public async Task DeleteAsync_RemovesContactChildrenAndAssociatedPhoto()
    {
        await using var fixture = await ContactServiceFixture.CreateAsync();
        var userId = await fixture.CreateUserAsync();
        var photoBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        var model = ContactServiceFixture.ValidContact();
        using var photoStream = new MemoryStream(photoBytes);
        model.Foto = new FormFile(photoStream, 0, photoBytes.Length, "Foto", "contact.png");

        var createResult = await fixture.ContactService.CreateAsync(model, userId);
        Assert.True(createResult.Succeeded);
        var contact = await fixture.ContactService.GetByIdAsync(createResult.Contact!.Id);
        var photoPath = Path.Combine(fixture.StoragePath, contact!.FotoFileName!);
        Assert.True(File.Exists(photoPath));

        var deleteResult = await fixture.ContactService.DeleteAsync(contact.Id);

        Assert.True(deleteResult.Succeeded);
        Assert.Empty(await fixture.Database.Context.Contacts.ToListAsync());
        Assert.Empty(await fixture.Database.Context.ContactPhones.ToListAsync());
        Assert.Empty(await fixture.Database.Context.ContactEmails.ToListAsync());
        Assert.False(File.Exists(photoPath));
    }

    private static async Task CreateSearchContactAsync(
        ContactServiceFixture fixture,
        int userId,
        string fullName,
        string dni,
        ContactType type,
        string phone,
        string email)
    {
        var nameParts = fullName.Split(' ', 2);
        var model = ContactServiceFixture.ValidContact(nameParts[0], dni, type);
        model.Apellidos = nameParts[1];
        model.Phones[0].Numero = phone;
        model.Emails[0].Correo = email;

        var result = await fixture.ContactService.CreateAsync(model, userId);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors));
    }
}
