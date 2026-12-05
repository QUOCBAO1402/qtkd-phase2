using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QTKD.Api.Data;

namespace QTKD.Tests.IntegrationTests;

// Factory khoi chay Web API trong bo nho va dung SQLite in-memory rieng biet, khong dung vao qtkd_db
public class QtkdWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection;

    public QtkdWebApplicationFactory()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        // Bat rang buoc khoa ngoai tren SQLite de mo phong sat PostgreSQL
        using SqliteCommand pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Go bo dang ky Npgsql DbContext cu de thay bang database kiem thu rieng
            services.RemoveAll(typeof(DbContextOptions<QtkdDbContext>));
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<QtkdDbContext>));
            services.RemoveAll(typeof(QtkdDbContext));

            services.AddDbContext<QtkdDbContext>(options =>
                options.UseSqlite(connection));

            using ServiceProvider sp = services.BuildServiceProvider();
            using IServiceScope scope = sp.CreateScope();
            QtkdDbContext db = scope.ServiceProvider.GetRequiredService<QtkdDbContext>();
            db.Database.EnsureCreated();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            connection.Dispose();
        }
    }
}
