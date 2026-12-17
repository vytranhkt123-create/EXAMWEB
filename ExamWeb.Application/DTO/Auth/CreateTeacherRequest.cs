using System.ComponentModel.DataAnnotations;

namespace ExamWeb.Application.DTO.Auth
{
    public sealed class CreateTeacherRequest
    {
        [Required, StringLength(80, MinimumLength = 3)]
        [RegularExpression(@"[a-zA-Z0-9._@+-]+")]
        public string Username { get; init; } = string.Empty;

        [Required, StringLength(120)]
        public string DisplayName { get; init; } = string.Empty;

        [Required, StringLength(128, MinimumLength = 12)]
        public string Password { get; init; } = string.Empty;

        public bool ReceiveExistingClassroom { get; init; }
    }

    public sealed record CreatedTeacherDto(int Id, string Username, string DisplayName, bool ReceivedExistingClassroom);
    public sealed record TeacherDirectoryDto(int Id, string Username, string DisplayName);
}
