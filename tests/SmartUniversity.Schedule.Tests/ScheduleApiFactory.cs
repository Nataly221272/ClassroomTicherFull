using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartUniversity.Schedule.Api.Data;

namespace SmartUniversity.Schedule.Tests;

public sealed class ScheduleApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"ScheduleTests_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<ScheduleDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ScheduleDbContext>>();
            services.RemoveAll<ScheduleDbContext>();

            services.AddDbContext<ScheduleDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }
}
