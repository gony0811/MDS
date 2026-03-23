using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MDS.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseSqlite($"Data Source={GetDbPath()}");

            return new AppDbContext(optionsBuilder.Options);
        }

        public static string GetDbPath()
        {
            var binDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
            return Path.Combine(binDir, "mds.db");
        }

        public static string GetDbPath(string baseDirectory)
        {
            return Path.Combine(baseDirectory, "mds.db");
        }
    }
}
