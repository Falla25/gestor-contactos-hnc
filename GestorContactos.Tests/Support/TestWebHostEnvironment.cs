using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace GestorContactos.Tests.Support;

internal sealed class TestWebHostEnvironment : IWebHostEnvironment, IDisposable
{
    public TestWebHostEnvironment(string rootPath)
    {
        ContentRootPath = rootPath;
        WebRootPath = Path.Combine(rootPath, "wwwroot");
        Directory.CreateDirectory(ContentRootPath);
        Directory.CreateDirectory(WebRootPath);
        ContentRootFileProvider = new PhysicalFileProvider(ContentRootPath);
        WebRootFileProvider = new PhysicalFileProvider(WebRootPath);
    }

    public string ApplicationName { get; set; } = "GestorContactos.Tests";
    public IFileProvider WebRootFileProvider { get; set; }
    public string WebRootPath { get; set; }
    public string EnvironmentName { get; set; } = "Testing";
    public string ContentRootPath { get; set; }
    public IFileProvider ContentRootFileProvider { get; set; }

    public void Dispose()
    {
        (WebRootFileProvider as IDisposable)?.Dispose();
        (ContentRootFileProvider as IDisposable)?.Dispose();
    }
}
