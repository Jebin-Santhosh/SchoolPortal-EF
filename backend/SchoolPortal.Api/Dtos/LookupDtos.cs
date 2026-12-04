namespace SchoolPortal.Api.Dtos;

public class SubjectDto
{
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = "";
}

public class StudentOption
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
}

public class PendingTeacher
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public DateTime DateOfBirth { get; set; }
    public DateTime CreatedAt { get; set; }
}