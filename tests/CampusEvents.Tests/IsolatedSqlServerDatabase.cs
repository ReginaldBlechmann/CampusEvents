using CampusEvents.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Tests;

public sealed class IsolatedSqlServerDatabase : IAsyncDisposable
{
    private const string Prefix = "CemsL02Test_";
    private const string DefaultMasterConnection =
        @"Server=localhost\SQLEXPRESS;Database=master;Trusted_Connection=True;TrustServerCertificate=True";
    private readonly string _masterConnection;
    private readonly string _databaseName;
    private bool _created;

    private IsolatedSqlServerDatabase(string masterConnection, string databaseName, string eventConnection)
    {
        _masterConnection = masterConnection;
        _databaseName = databaseName;
        ConnectionString = eventConnection;
    }

    public string ConnectionString { get; }

    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(ConnectionString).Options;
        return new ApplicationDbContext(options);
    }

    public static async Task<IsolatedSqlServerDatabase> CreateAsync()
    {
        string raw = Environment.GetEnvironmentVariable("CEMS_TEST_SQLSERVER") ?? DefaultMasterConnection;
        var master = new SqlConnectionStringBuilder(raw);

        if (!string.Equals(master.InitialCatalog, "master", StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(master.AttachDBFilename))
        {
            throw new InvalidOperationException(
                "CEMS_TEST_SQLSERVER must target the master catalog without AttachDBFilename.");
        }

        if (master.ConnectTimeout < 30)
        {
            master.ConnectTimeout = 30;
        }

        string name = Prefix + Guid.NewGuid().ToString("N");
        var target = new SqlConnectionStringBuilder(master.ConnectionString)
        {
            InitialCatalog = name
        };
        var database = new IsolatedSqlServerDatabase(master.ConnectionString, name, target.ConnectionString);

        try
        {
            await using var context = database.CreateContext();
            await context.Database.MigrateAsync();
            database._created = true;
            return database;
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (!_created)
        {
            return;
        }

        await using (var targetConnection = new SqlConnection(ConnectionString))
        {
            SqlConnection.ClearPool(targetConnection);
        }

        await using var connection = new SqlConnection(_masterConnection);
        await connection.OpenAsync();

        await using var exists = new SqlCommand("SELECT DB_ID(@name)", connection);
        exists.Parameters.AddWithValue("@name", _databaseName);
        var databaseId = await exists.ExecuteScalarAsync();

        if (databaseId is not null && databaseId is not DBNull)
        {
            string identifier = "[" + _databaseName.Replace("]", "]]") + "]";
            string sql =
                "IF DB_ID(@name) IS NOT NULL BEGIN " +
                "ALTER DATABASE " + identifier + " SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                "DROP DATABASE " + identifier + "; " +
                "END";
            await using var drop = new SqlCommand(sql, connection);
            drop.Parameters.AddWithValue("@name", _databaseName);
            await drop.ExecuteNonQueryAsync();
        }

        _created = false;
    }
}