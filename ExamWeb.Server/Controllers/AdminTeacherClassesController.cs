using ExamWeb.Application.DTO.OnlineClass;
using ExamWeb.Application.DTO.Students;
using ExamWeb.Application.IService;
using ExamWeb.Domain.DomainExceptions;
using ExamWeb.Domain.Entity.Accounts;
using ExamWeb.Domain.Entity.OnlineClasses;
using ExamWeb.Infrastructure.Data;
using ExamWeb.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamWeb.Server.Controllers
{
    [ApiController]
    [Route("api/teachers/{teacherId:int}/classes")]
    [Authorize(Roles = AccountRoles.Admin)]
    public sealed class AdminTeacherClassesController(
        AppDbContext db,
        CurrentUserService currentUser,
        IOnlineClassService classes,
        IStudentService students,
        IOnlineClassRealtimeNotifier notifier) : ControllerBase
    {
        [HttpGet]
        public Task<IActionResult> GetClasses(int teacherId, CancellationToken cancellationToken) =>
            InClassroomAsync(teacherId, async () => Ok(new
            {
                classes = await classes.GetAccessibleRoomsAsync(cancellationToken),
                students = await students.GetStudentsAsync(cancellationToken)
            }), cancellationToken);

        [HttpPost]
        public Task<IActionResult> CreateClass(
            int teacherId, CreateOnlineClassRoomRequest request, CancellationToken cancellationToken) =>
            InClassroomAsync(teacherId, async () =>
                StatusCode(StatusCodes.Status201Created, await classes.CreateRoomAsync(request, cancellationToken)), cancellationToken);

        [HttpPut("{classId}")]
        public Task<IActionResult> UpdateClass(
            int teacherId, string classId, UpdateOnlineClassRoomRequest request, CancellationToken cancellationToken) =>
            InClassroomAsync(teacherId, async () =>
            {
                var classroom = await classes.UpdateRoomAsync(classId, request, cancellationToken);
                return classroom == null ? NotFound() : Ok(classroom);
            }, cancellationToken);

        [HttpDelete("{classId}")]
        public Task<IActionResult> DeleteClass(int teacherId, string classId, CancellationToken cancellationToken) =>
            InClassroomAsync(teacherId, async () =>
                await classes.DeleteClassAsync(classId, cancellationToken) ? NoContent() : NotFound(), cancellationToken);

        [HttpPut("{classId}/students/{studentId:int}/membership")]
        public Task<IActionResult> EnrollStudent(int teacherId, string classId, int studentId, CancellationToken cancellationToken) =>
            InClassroomAsync(teacherId, async () =>
            {
                if (!await ClassExistsAsync(classId, cancellationToken) ||
                    !await db.Accounts.AnyAsync(x => x.Id == studentId && x.Role == AccountRoles.Student, cancellationToken))
                {
                    return NotFound();
                }

                var assignment = await classes.AssignRoomMembersAsync(classId,
                    new AssignClassRoomMembersRequest { AccountIds = [studentId] }, cancellationToken);
                return Ok(assignment);
            }, cancellationToken);

        [HttpPost("{classId}/students")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public Task<IActionResult> CreateStudent(
            int teacherId, string classId, CreateStudentRequest request, CancellationToken cancellationToken) =>
            InClassroomAsync(teacherId, async () =>
            {
                var strategy = db.Database.CreateExecutionStrategy();
                StudentDto? created = null;
                var student = await strategy.ExecuteAsync(async () =>
                {
                    db.ChangeTracker.Clear();
                    if (created != null && await IsClassMemberAsync(classId, created.Id, cancellationToken))
                    {
                        return created;
                    }

                    await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
                    if (!await ClassExistsAsync(classId, cancellationToken)) return null;

                    created = await students.CreateStudentAsync(request, cancellationToken);
                    db.ClassRoomMembers.Add(new ClassRoomMember(classId, created.Id, currentUser.AccountId));
                    await db.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                    return created;
                });

                if (student == null) return NotFound();

                await notifier.BroadcastAsync("online-class-rooms-updated", new { roomId = classId }, cancellationToken);
                return StatusCode(StatusCodes.Status201Created, student);
            }, cancellationToken);

        [HttpPut("{classId}/students/{studentId:int}")]
        public Task<IActionResult> UpdateStudent(
            int teacherId, string classId, int studentId, UpdateStudentRequest request, CancellationToken cancellationToken) =>
            InClassroomAsync(teacherId, async () =>
            {
                if (!await IsClassMemberAsync(classId, studentId, cancellationToken)) return NotFound();

                var student = await students.UpdateStudentAsync(studentId, request, cancellationToken);
                if (student == null) return NotFound();

                await notifier.BroadcastAsync("online-class-rooms-updated", new { roomId = classId }, cancellationToken);
                return Ok(student);
            }, cancellationToken);

        [HttpDelete("{classId}/students/{studentId:int}/membership")]
        public Task<IActionResult> RemoveStudent(int teacherId, string classId, int studentId, CancellationToken cancellationToken) =>
            InClassroomAsync(teacherId, async () =>
                await classes.RemoveRoomStudentAsync(classId, studentId, cancellationToken) ? NoContent() : NotFound(), cancellationToken);

        private Task<bool> ClassExistsAsync(string classId, CancellationToken cancellationToken) =>
            db.OnlineClassRooms.AnyAsync(x => x.Id == classId, cancellationToken);

        private Task<bool> IsClassMemberAsync(string classId, int studentId, CancellationToken cancellationToken) =>
            db.ClassRoomMembers.AnyAsync(x => x.RoomId == classId && x.AccountId == studentId, cancellationToken);

        private async Task<IActionResult> InClassroomAsync(
            int teacherId, Func<Task<IActionResult>> action, CancellationToken cancellationToken)
        {
            currentUser.SetAdministrativeTeacher(teacherId);
            try
            {
                if (!await db.Accounts.AnyAsync(x => x.Id == teacherId && x.Role == AccountRoles.Teacher, cancellationToken))
                {
                    return NotFound();
                }

                return await action();
            }
            catch (DomainException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            finally
            {
                currentUser.SetAdministrativeTeacher(null);
            }
        }
    }
}
