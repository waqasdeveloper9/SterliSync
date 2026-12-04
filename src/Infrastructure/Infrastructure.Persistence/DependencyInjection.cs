using Core.Contracts.Interfaces;
using Infrastructure.Persistence.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Infrastructure.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rawConn = configuration.GetConnectionString("DefaultConnection")
                      ?? configuration["DATABASE_URL"];

        var connectionString = NormalizePostgresConnectionString(rawConn);

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorCodesToAdd: null);
            });
        });

        services.AddDataProtection();
        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();

        return services;
    }

    /// <summary>
    /// Converts Neon/Render postgresql:// URI format into Npgsql keyword/value connection string.
    /// </summary>
    public static string NormalizePostgresConnectionString(string? rawConnection)
    {
        if (string.IsNullOrWhiteSpace(rawConnection))
        {
            return "Host=localhost;Port=5432;Database=ebay_uk_hub;Username=postgres;Password=postgres";
        }

        if (!rawConnection.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !rawConnection.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return rawConnection;
        }

        var uri = new Uri(rawConnection);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            SslMode = SslMode.Require
        };

        return builder.ConnectionString;
    }
}
