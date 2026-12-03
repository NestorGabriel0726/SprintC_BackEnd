using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SistemaBancario.Api.Data;

public sealed class BancoDesignTimeFactory : IDesignTimeDbContextFactory<BancoDbContext>
{
    public BancoDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddUserSecrets<BancoDesignTimeFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();
        var connection = configuration.GetConnectionString("Banco")
            ?? "Server=localhost;Port=3306;Database=sistema_bancario;User ID=root;";
        return new BancoDbContext(new DbContextOptionsBuilder<BancoDbContext>()
            .UseMySql(connection, new MySqlServerVersion(new Version(8, 4, 0))).Options);
    }
}
