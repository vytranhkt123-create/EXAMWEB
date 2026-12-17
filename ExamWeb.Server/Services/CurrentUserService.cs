using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ExamWeb.Application.IService;
using ExamWeb.Domain.Entity.Accounts;

namespace ExamWeb.Server.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private int? _administrativeTeacherId;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public bool IsAuthenticated => AccountId.HasValue;

        public bool IsTeacher => Role == AccountRoles.Teacher;
        public bool CanManageClasses => IsTeacher || _administrativeTeacherId.HasValue;

        public bool IsStudent => Role == AccountRoles.Student;

        public int? TeacherId => _administrativeTeacherId ?? ReadTeacherId(_httpContextAccessor.HttpContext?.User);

        internal void SetAdministrativeTeacher(int? teacherId)
        {
            if (Role != AccountRoles.Admin)
            {
                throw new InvalidOperationException("Only system administrators can select a teacher for class management.");
            }

            _administrativeTeacherId = teacherId;
        }

        public const string TeacherIdClaim = "examweb_teacher_id";

        public static int? ReadTeacherId(ClaimsPrincipal? user) =>
            int.TryParse(user?.FindFirstValue(TeacherIdClaim), out var teacherId) && teacherId > 0
                ? teacherId
                : null;

        public int? AccountId
        {
            get
            {
                var user = _httpContextAccessor.HttpContext?.User;
                if (user?.Identity?.IsAuthenticated != true)
                {
                    return null;
                }

                var idValue = user.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);

                return int.TryParse(idValue, out var accountId) ? accountId : null;
            }
        }

        public string? Username =>
            _httpContextAccessor.HttpContext?.User?.FindFirstValue("username");

        public string? DisplayName =>
            _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Name);

        public string? Role =>
            _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Role)
            ?? _httpContextAccessor.HttpContext?.User?.FindFirstValue("role");
    }
}
