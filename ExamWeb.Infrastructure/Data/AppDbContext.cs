using ExamWeb.Domain.Entity.Answers;
using ExamWeb.Domain.Entity.ExamAttempts;
using ExamWeb.Domain.Entity.Accounts;
using ExamWeb.Domain.Entity.Chats;
using ExamWeb.Domain.Entity.ExamMonitorEvents;
using ExamWeb.Domain.Entity.OnlineClasses;
using ExamWeb.Domain.Entity.Questions;
using ExamWeb.Domain.Entity.Schedules;
using ExamWeb.Domain.Entity.Tests;
using ExamWeb.Domain.Entity.Arenas;
using ExamWeb.Application.IService;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace ExamWeb.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        internal const string TeacherKey = "TeacherId";
        private readonly ICurrentUserService? _currentUser;

        public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUserService? currentUser = null)
            : this((DbContextOptions)options, currentUser) { }

        protected AppDbContext(DbContextOptions options, ICurrentUserService? currentUser) : base(options)
        {
            _currentUser = currentUser;
        }

        private int? CurrentTeacherId => _currentUser?.TeacherId;
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

            var accounts = modelBuilder.Entity<Account>();
            accounts.Property(x => x.TeacherId).IsConcurrencyToken();
            accounts.HasIndex(x => x.TeacherId);
            accounts.HasQueryFilter(x => CurrentTeacherId != null &&
                ((x.Role == AccountRoles.Teacher && x.Id == CurrentTeacherId) ||
                 (x.Role == AccountRoles.Student && x.TeacherId == CurrentTeacherId)));

            ScopeToTeacher<Test>(modelBuilder);
            ScopeToTeacher<TestStudentAccess>(modelBuilder);
            ScopeToTeacher<Question>(modelBuilder);
            ScopeToTeacher<Answer>(modelBuilder);
            ScopeToTeacher<ExamAttempt>(modelBuilder);
            ScopeToTeacher<ExamMonitorEvent>(modelBuilder);
            ScopeToTeacher<ClassMaterial>(modelBuilder);
            ScopeToTeacher<OnlineClassState>(modelBuilder);
            ScopeToTeacher<WhiteboardSnapshot>(modelBuilder);
            ScopeToTeacher<OnlineChatMessage>(modelBuilder);
            ScopeToTeacher<OnlineClassRoom>(modelBuilder);
            ScopeToTeacher<ClassRoomMember>(modelBuilder);
            ScopeToTeacher<ClassVideoMaterial>(modelBuilder);
            ScopeToTeacher<ClassSchedule>(modelBuilder);
            ScopeToTeacher<ScheduleAttendance>(modelBuilder);
            ScopeToTeacher<Arena>(modelBuilder);
            ScopeToTeacher<ChatRoom>(modelBuilder);
            ScopeToTeacher<ChatRoomParticipant>(modelBuilder);
            ScopeToTeacher<ChatMessage>(modelBuilder);
            ScopeToTeacher<ChatReaction>(modelBuilder);
            ScopeToTeacher<ChatReadReceipt>(modelBuilder);

            modelBuilder.Entity<LegacyClassroomAssignment>()
                .ToTable("LegacyClassroomAssignments")
                .HasData(new LegacyClassroomAssignment { Id = 1 });
        }

        private void ScopeToTeacher<TEntity>(ModelBuilder modelBuilder) where TEntity : class
        {
            var entity = modelBuilder.Entity<TEntity>();
            entity.Property<int?>(TeacherKey).IsConcurrencyToken();
            entity.HasIndex(TeacherKey);
            entity.HasQueryFilter(row => CurrentTeacherId != null &&
                EF.Property<int?>(row, TeacherKey) == CurrentTeacherId);
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            ApplyTeacherOwnership();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            ApplyTeacherOwnership();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private void ApplyTeacherOwnership()
        {
            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted) ||
                    entry.Metadata.FindProperty(TeacherKey) == null ||
                    entry.Entity is Account { Role: not AccountRoles.Student })
                {
                    continue;
                }

                var teacherId = CurrentTeacherId
                    ?? throw new InvalidOperationException("A classroom operation requires a teacher scope.");
                var ownership = entry.Property(TeacherKey);
                if (entry.State == EntityState.Added)
                {
                    ownership.CurrentValue = teacherId;
                }
                else if (!Equals(ownership.OriginalValue, teacherId) || !Equals(ownership.CurrentValue, teacherId))
                {
                    throw new InvalidOperationException("A classroom record cannot be changed outside its teacher scope.");
                }
            }
        }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<TestStudentAccess> TestStudentAccesses { get; set; }
        public DbSet<Test> Tests { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<Answer> Answers { get; set; }
        public DbSet<ExamAttempt> ExamAttempts { get; set; }
        public DbSet<ExamMonitorEvent> ExamMonitorEvents { get; set; }
        public DbSet<ClassMaterial> ClassMaterials { get; set; }
        public DbSet<OnlineClassState> OnlineClassStates { get; set; }
        public DbSet<WhiteboardSnapshot> WhiteboardSnapshots { get; set; }
        public DbSet<OnlineChatMessage> OnlineChatMessages { get; set; }
        public DbSet<OnlineClassRoom> OnlineClassRooms { get; set; }
        public DbSet<ClassRoomMember> ClassRoomMembers { get; set; }
        public DbSet<ClassVideoMaterial> ClassVideoMaterials { get; set; }
        public DbSet<ClassSchedule> ClassSchedules { get; set; }
        public DbSet<ScheduleAttendance> ScheduleAttendances { get; set; }
        public DbSet<Arena> Arenas { get; set; }
        public DbSet<ChatRoom> ChatRooms { get; set; }
        public DbSet<ChatRoomParticipant> ChatRoomParticipants { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<ChatReaction> ChatReactions { get; set; }
        public DbSet<ChatReadReceipt> ChatReadReceipts { get; set; }
    }
}
