using System.Security.Cryptography.X509Certificates;
using ExamWeb.Application.IService;
using ExamWeb.Domain.Entity.Accounts;
using ExamWeb.Domain.Entity.Chats;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql;

namespace ExamWeb.Infrastructure.Data
{
    public sealed class PostgreSqlAppDbContext(
        DbContextOptions<PostgreSqlAppDbContext> options,
        ICurrentUserService? currentUser = null) : AppDbContext(options, currentUser)
    {
        public static string WithRootCertificate(string connectionString, string? rootCertificate)
        {
            if (string.IsNullOrWhiteSpace(rootCertificate))
            {
                return connectionString;
            }

            using var certificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(rootCertificate));
            var certificateDirectory = Directory.CreateTempSubdirectory("examweb-postgres-");
            var certificatePath = Path.Combine(certificateDirectory.FullName, "root.pem");
            File.WriteAllText(certificatePath, certificate.ExportCertificatePem());

            // EF opens a separate connection to check whether the database exists.
            // Use the connection string so that connection also verifies the CA.
            return new NpgsqlConnectionStringBuilder(connectionString)
            {
                RootCertificate = certificatePath,
                SslMode = SslMode.VerifyFull
            }.ConnectionString;
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // SQL Server datetime2 stores these timestamps without a time-zone marker.
            configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasPostgresExtension("citext");
            modelBuilder.Entity<Account>().Property(account => account.Username).HasColumnType("citext");

            var chatRoom = modelBuilder.Entity<ChatRoom>();
            chatRoom.HasIndex(room => room.DirectKey).HasFilter("\"DirectKey\" IS NOT NULL");
            chatRoom.HasIndex(room => new { room.Type, room.ScopeId }).HasFilter("\"ScopeId\" IS NOT NULL");
        }

        private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
            timestamp => timestamp.Kind == DateTimeKind.Local
                ? timestamp.ToUniversalTime()
                : DateTime.SpecifyKind(timestamp, DateTimeKind.Utc),
            timestamp => timestamp);
    }
}
