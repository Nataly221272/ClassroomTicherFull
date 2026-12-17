using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SmartUniversity.Science.Api.Data;

public sealed class ScienceDbContextFactory : IDesignTimeDbContextFactory<ScienceDbContext>
{
    public ScienceDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets(typeof(ScienceDbContextFactory).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("ScienceDatabase")
            ?? throw new InvalidOperationException("Не задана строка подключения ConnectionStrings:ScienceDatabase.");

        var options = new DbContextOptionsBuilder<ScienceDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ScienceDbContext(options);
    }
}
