using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartUniversity.Science.Api.Data;

namespace SmartUniversity.Science.Tests;

public sealed class ScienceApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = "ScienceTests_" + Guid.NewGuid().ToString("N");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<ScienceDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ScienceDbContext>>();
            services.RemoveAll<ScienceDbContext>();
            services.AddDbContext<ScienceDbContext>(options => options.UseInMemoryDatabase(_databaseName));
        });
    }
}
