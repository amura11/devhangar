using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DevHangar.Data;

/// <summary>
/// Used only by `dotnet ef` to create migrations.
/// </summary>
public class DesignTimeDbFactory : IDesignTimeDbContextFactory<DevHangarDb>
{
    public DevHangarDb CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<DevHangarDb>();
        builder.UseSqlite("Data Source=design-time.db");

        return new DevHangarDb(builder.Options);
    }
}
