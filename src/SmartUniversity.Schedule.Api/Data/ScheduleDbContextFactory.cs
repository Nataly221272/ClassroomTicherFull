using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace SmartUniversity.Schedule.Api.Data;

public sealed class ScheduleDbContextFactory : IDesignTimeDbContextFactory<ScheduleDbContext>
{
    public ScheduleDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets(typeof(ScheduleDbContextFactory).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("ScheduleDatabase")
            ?? throw new InvalidOperationException("Не задана строка подключения ConnectionStrings:ScheduleDatabase.");

        var options = new DbContextOptionsBuilder<ScheduleDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ScheduleDbContext(options);
    }
}
