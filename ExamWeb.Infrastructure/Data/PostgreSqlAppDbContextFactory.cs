using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ExamWeb.Infrastructure.Data
{
    public sealed class PostgreSqlAppDbContextFactory : IDesignTimeDbContextFactory<PostgreSqlAppDbContext>
    {
        public PostgreSqlAppDbContext CreateDbContext(string[] args)
        {
            var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__PostgreSql")
                ?? "Host=localhost;Database=ExamWebDesignTime;Username=postgres";
            connectionString = PostgreSqlAppDbContext.WithRootCertificate(connectionString,
                Environment.GetEnvironmentVariable("Database__PostgreSqlRootCertificate"));

            var options = new DbContextOptionsBuilder<PostgreSqlAppDbContext>().UseNpgsql(connectionString);
            return new PostgreSqlAppDbContext(options.Options);
        }
    }
}
