using ExamWeb.Application.DTO.Auth;
using ExamWeb.Domain.DomainExceptions;
using ExamWeb.Domain.Entity.Accounts;
using ExamWeb.Infrastructure.Data;
using ExamWeb.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace ExamWeb.Infrastructure.Services
{
    public sealed class TeacherAccountService(AppDbContext dbContext)
    {
        public async Task<IReadOnlyList<TeacherDirectoryDto>> GetTeachersAsync(CancellationToken cancellationToken) =>
            await dbContext.Accounts.IgnoreQueryFilters()
                .Where(x => x.Role == AccountRoles.Teacher)
                .OrderBy(x => x.DisplayName)
                .ThenBy(x => x.Id)
                .Select(x => new TeacherDirectoryDto(x.Id, x.Username, x.DisplayName))
                .ToListAsync(cancellationToken);

        public Task<bool> CanAssignExistingClassroomAsync(CancellationToken cancellationToken) =>
            dbContext.Set<LegacyClassroomAssignment>()
                .AnyAsync(x => x.Id == 1 && x.TeacherId == null, cancellationToken);

        public async Task<CreatedTeacherDto> CreateAsync(CreateTeacherRequest request, CancellationToken cancellationToken)
        {
            var username = request.Username.Trim().ToLowerInvariant();
            var displayName = request.DisplayName.Trim();
            var passwordHash = PasswordHashing.Hash(request.Password);
            var strategy = dbContext.Database.CreateExecutionStrategy();

            try
            {
                return await strategy.ExecuteAsync(async () =>
                {
                    dbContext.ChangeTracker.Clear();
                    if (await UsernameExistsAsync(username, cancellationToken))
                    {
                        throw new DomainException("Tên đăng nhập đã được sử dụng.");
                    }

                    await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
                    var teacher = new Account(username, displayName, AccountRoles.Teacher);
                    teacher.ChangePasswordHash(passwordHash);
                    dbContext.Accounts.Add(teacher);
                    await dbContext.SaveChangesAsync(cancellationToken);

                    if (request.ReceiveExistingClassroom)
                    {
                        await AssignExistingClassroomAsync(teacher.Id, cancellationToken);
                    }

                    await transaction.CommitAsync(cancellationToken);
                    return new CreatedTeacherDto(teacher.Id, teacher.Username, teacher.DisplayName, request.ReceiveExistingClassroom);
                });
            }
            catch (DbUpdateException)
            {
                if (await UsernameExistsAsync(username, cancellationToken))
                {
                    throw new DomainException("Tên đăng nhập đã được sử dụng.");
                }

                throw;
            }
        }

        private Task<bool> UsernameExistsAsync(string username, CancellationToken cancellationToken) =>
            dbContext.Accounts.IgnoreQueryFilters().AnyAsync(x => x.Username == username, cancellationToken);

        private async Task AssignExistingClassroomAsync(int teacherId, CancellationToken cancellationToken)
        {
            var claimed = await dbContext.Set<LegacyClassroomAssignment>()
                .Where(x => x.Id == 1 && x.TeacherId == null)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.TeacherId, teacherId), cancellationToken);
            if (claimed == 0)
            {
                throw new DomainException("Dữ liệu lớp học cũ đã được chuyển cho một giáo viên.");
            }

            await dbContext.Accounts.IgnoreQueryFilters()
                .Where(x => x.Role == AccountRoles.Student && x.TeacherId == null)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.TeacherId, teacherId), cancellationToken);

            var sql = dbContext.GetService<ISqlGenerationHelper>();
            var teacher = sql.DelimitIdentifier(AppDbContext.TeacherKey);
            var id = sql.DelimitIdentifier("Id");

            // Identifiers come from the EF model. The teacher ID remains a database parameter.
            foreach (var entity in dbContext.Model.GetEntityTypes()
                .Where(x => x.FindProperty(AppDbContext.TeacherKey)?.IsShadowProperty() == true))
            {
                var table = sql.DelimitIdentifier(entity.GetTableName()!, entity.GetSchema());
                var keyUpdate = entity.ClrType == typeof(Domain.Entity.OnlineClasses.OnlineClassState)
                    ? $", {id} = {{0}}"
                    : string.Empty;
                var updateOwnership = $"UPDATE {table} SET {teacher} = {{0}}{keyUpdate} WHERE {teacher} IS NULL";
                await dbContext.Database.ExecuteSqlRawAsync(updateOwnership, new object[] { teacherId }, cancellationToken);
            }

            // Keep the messages and their original authors in migrated direct conversations.
            string Identifier(string name) => sql.DelimitIdentifier(name);
            var participants = Identifier("ChatRoomParticipants");
            var rooms = Identifier("ChatRooms");
            var accounts = Identifier("Accounts");
            var roomId = Identifier("RoomId");
            var accountId = Identifier("AccountId");
            var joinedAt = Identifier("JoinedAt");
            var insertParticipants = $$"""
                INSERT INTO {{participants}} ({{roomId}}, {{accountId}}, {{joinedAt}}, {{teacher}})
                SELECT DISTINCT p.{{roomId}}, {0}, {1}, {0}
                FROM {{participants}} p
                JOIN {{rooms}} r ON r.{{id}} = p.{{roomId}}
                JOIN {{accounts}} a ON a.{{id}} = p.{{accountId}}
                WHERE p.{{teacher}} = {0} AND r.{{Identifier("Type")}} = {2} AND a.{{Identifier("Role")}} = {3}
                """;
            await dbContext.Database.ExecuteSqlRawAsync(insertParticipants,
                new object[] { teacherId, DateTime.UtcNow, "Direct", AccountRoles.Admin }, cancellationToken);
        }
    }
}
