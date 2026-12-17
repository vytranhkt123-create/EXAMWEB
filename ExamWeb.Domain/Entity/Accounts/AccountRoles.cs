namespace ExamWeb.Domain.Entity.Accounts
{
    public static class AccountRoles
    {
        public const string Admin = "Admin";
        public const string Teacher = "Teacher";
        public const string Student = "User";
        public const string Classroom = Teacher + "," + Student;
    }
}
