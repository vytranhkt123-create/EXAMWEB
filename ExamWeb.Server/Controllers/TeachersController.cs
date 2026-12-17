using ExamWeb.Application.DTO.Auth;
using ExamWeb.Domain.DomainExceptions;
using ExamWeb.Domain.Entity.Accounts;
using ExamWeb.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamWeb.Server.Controllers
{
    [ApiController]
    [Route("api/teachers")]
    [Authorize(Roles = AccountRoles.Admin)]
    public sealed class TeachersController(TeacherAccountService teachers) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<TeacherDirectoryDto>>> GetTeachers(CancellationToken cancellationToken)
        {
            return Ok(await teachers.GetTeachersAsync(cancellationToken));
        }

        [HttpGet("setup")]
        public async Task<IActionResult> GetSetup(CancellationToken cancellationToken)
        {
            var canAssignExistingClassroom = await teachers.CanAssignExistingClassroomAsync(cancellationToken);
            return Ok(new { canAssignExistingClassroom });
        }

        [HttpPost]
        public async Task<ActionResult<CreatedTeacherDto>> Create(CreateTeacherRequest request, CancellationToken cancellationToken)
        {
            try
            {
                var teacher = await teachers.CreateAsync(request, cancellationToken);
                return StatusCode(StatusCodes.Status201Created, teacher);
            }
            catch (DomainException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
