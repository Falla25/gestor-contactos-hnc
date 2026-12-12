using GestorContactos.Models;
using GestorContactos.Services;
using GestorContactos.ViewModels;
using Microsoft.Extensions.Configuration;

namespace GestorContactos.Tests.Support;

internal sealed class ContactServiceFixture : IAsyncDisposable
{
    private readonly TestWebHostEnvironment _environment;
    private readonly string _rootPath;

    private ContactServiceFixture(
        SqliteTestDatabase database,
        TestWebHostEnvironment environment,
        string rootPath,
        LocalFileStorageService fileStorageService)
    {
        Database = database;
        _environment = environment;
        _rootPath = rootPath;
        FileStorage = fileStorageService;
        ContactService = new ContactService(Database.Context, FileStorage);
    }

    public SqliteTestDatabase Database { get; }
    public LocalFileStorageService FileStorage { get; }
    public ContactService ContactService { get; }
    public string StoragePath => Path.Combine(_rootPath, "Storage", "Uploads");

    public static async Task<ContactServiceFixture> CreateAsync()
    {
        var rootPath = Path.Combine(
            Path.GetTempPath(),
            $"gestor-contactos-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(rootPath);

        var environment = new TestWebHostEnvironment(rootPath);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["UPLOAD_STORAGE_PATH"] = Path.Combine("Storage", "Uploads")
            })
            .Build();
        var fileStorageService = new LocalFileStorageService(configuration, environment);
        var database = await SqliteTestDatabase.CreateAsync();

        return new ContactServiceFixture(database, environment, rootPath, fileStorageService);
    }

    public async Task<int> CreateUserAsync()
    {
        var user = new User
        {
            Nombre = "Prueba",
            Email = $"prueba-{Guid.NewGuid():N}@example.test",
            PasswordHash = "not-used",
            CreatedAt = DateTime.UtcNow
        };
        Database.Context.Users.Add(user);
        await Database.Context.SaveChangesAsync();
        return user.Id;
    }

    public static ContactFormViewModel ValidContact(
        string nombre = "María",
        string dni = "12345678",
        ContactType tipo = ContactType.Cliente)
    {
        return new ContactFormViewModel
        {
            Nombres = nombre,
            Apellidos = "Prueba",
            Dni = dni,
            Tipo = tipo,
            Phones =
            [
                new ContactPhoneInputViewModel
                {
                    Numero = "912345678",
                    Etiqueta = "Móvil"
                }
            ],
            Emails =
            [
                new ContactEmailInputViewModel
                {
                    Correo = "persona@example.test",
                    Etiqueta = "Personal"
                }
            ]
        };
    }

    public async ValueTask DisposeAsync()
    {
        await Database.DisposeAsync();
        _environment.Dispose();
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, recursive: true);
        }
    }
}
