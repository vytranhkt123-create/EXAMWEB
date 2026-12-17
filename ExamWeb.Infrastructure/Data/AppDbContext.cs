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
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace ExamWeb.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : this((DbContextOptions)options) { }

        protected AppDbContext(DbContextOptions options) : base(options) { }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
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
