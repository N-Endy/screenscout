using DoomsDay.Api.Data;
using Npgsql;

namespace DoomsDay.Api.Tests;

public sealed class ConnectionStringHelperTests
{
    [Fact]
    public void Normalize_ConvertsRailwayPostgresUriToNpgsqlConnectionString()
    {
        var uri = "postgresql://postgres:secretPass@shortline.proxy.rlwy.net:12345/railway";

        var normalized = ConnectionStringHelper.Normalize(uri);
        var builder = new NpgsqlConnectionStringBuilder(normalized);

        Assert.Equal("shortline.proxy.rlwy.net", builder.Host);
        Assert.Equal(12345, builder.Port);
        Assert.Equal("railway", builder.Database);
        Assert.Equal("postgres", builder.Username);
        Assert.Equal("secretPass", builder.Password);
        Assert.Equal(SslMode.Require, builder.SslMode);
    }

    [Fact]
    public void Normalize_PreservesKeyValueConnectionString()
    {
        var raw = "Host=localhost;Port=5432;Database=doomsday_dev;Username=postgres;Password=postgres";

        Assert.Equal(raw, ConnectionStringHelper.Normalize(raw));
    }
}
