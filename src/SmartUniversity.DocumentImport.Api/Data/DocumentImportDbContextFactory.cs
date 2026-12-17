using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace SmartUniversity.DocumentImport.Api.Data;

public sealed class DocumentImportDbContextFactory : IDesignTimeDbContextFactory<DocumentImportDbContext>
{
    public DocumentImportDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets(typeof(DocumentImportDbContextFactory).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DocumentImportDatabase")
            ?? throw new InvalidOperationException("Не задана строка подключения ConnectionStrings:DocumentImportDatabase.");

        var options = new DbContextOptionsBuilder<DocumentImportDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new DocumentImportDbContext(options);
    }
}
