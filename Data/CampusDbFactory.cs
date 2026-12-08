using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CampusEvents.Data;

public sealed class CampusDbFactory : IDesignTimeDbContextFactory<CampusDbContext>
{
    public CampusDbContext CreateDbContext(string[] args)
    {
        // Scaffolding does not connect. Database update requires an explicit approved target.
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=CampusEventsDevelopment;Integrated Security=true;TrustServerCertificate=true";
        return new CampusDbContext(new DbContextOptionsBuilder<CampusDbContext>().UseSqlServer(connection).Options);
    }
}
