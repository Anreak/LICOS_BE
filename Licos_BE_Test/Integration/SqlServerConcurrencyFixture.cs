using licos_be.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Licos_BE_Test.Integration;

public sealed class SqlServerConcurrencyFixture : IAsyncLifetime
{
    private const string ConnectionEnvVar = "LICOS_TEST_SQLSERVER_CONNECTION";

    private string? _databaseName;

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var baseConnectionString = Environment.GetEnvironmentVariable(ConnectionEnvVar);
        if (string.IsNullOrWhiteSpace(baseConnectionString))
        {
            throw new InvalidOperationException(
                $"Thiếu biến môi trường {ConnectionEnvVar}. Hãy cấu hình SQL Server connection string để chạy integration concurrency tests.");
        }

        var builder = new SqlConnectionStringBuilder(baseConnectionString)
        {
            InitialCatalog = $"LICOS_INT_CONCURRENCY_{Guid.NewGuid():N}"
        };

        _databaseName = builder.InitialCatalog;
        ConnectionString = builder.ConnectionString;

        await using var db = CreateDbContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString) || string.IsNullOrWhiteSpace(_databaseName))
        {
            return;
        }

        await using var db = CreateDbContext();
        await db.Database.EnsureDeletedAsync();
    }

    public LicosDbContext CreateDbContext(params IInterceptor[] interceptors)
    {
        var builder = new DbContextOptionsBuilder<LicosDbContext>()
            .UseSqlServer(ConnectionString);

        if (interceptors.Length > 0)
        {
            builder.AddInterceptors(interceptors);
        }

        return new LicosDbContext(builder.Options);
    }
}

[CollectionDefinition(Name)]
public sealed class SqlServerConcurrencyCollection : ICollectionFixture<SqlServerConcurrencyFixture>
{
    public const string Name = "SqlServerConcurrency";
}
