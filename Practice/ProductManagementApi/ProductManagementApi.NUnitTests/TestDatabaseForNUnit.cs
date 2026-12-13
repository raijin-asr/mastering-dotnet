using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ProductManagementApi.Data;

namespace ProductManagementApi.NUnitTests;

public class TestDatabaseForNUnit: IDisposable  //NUnit need IDisposable explicitly for using keyword used in test to auto dispose of object
{

    private readonly SqliteConnection _connection;

    public AppDbContext Context { get; }

    public TestDatabaseForNUnit()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new AppDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}