using DoomsDay.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DoomsDay.Api.Tests;

public sealed class TestWebAppFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"doomsday-test-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Testing:UseInMemoryDatabase", "true");
        builder.UseSetting("Hangfire:Enabled", "false");
        builder.UseSetting("Database:AutoMigrateAndSeed", "true");

        builder.ConfigureServices(services =>
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }
}
