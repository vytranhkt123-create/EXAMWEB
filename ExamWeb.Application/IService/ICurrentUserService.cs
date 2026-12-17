namespace ExamWeb.Application.IService
{
    public interface ICurrentUserService
    {
        int? AccountId { get; }
        int? TeacherId { get; }
        string? Username { get; }
        string? DisplayName { get; }
        string? Role { get; }
        bool IsAuthenticated { get; }
        bool IsTeacher { get; }
        bool CanManageClasses { get; }
        bool IsStudent { get; }
    }
}
