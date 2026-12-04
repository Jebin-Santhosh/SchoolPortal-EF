namespace SchoolPortal.Api.Dtos;

public class MarkDto
{
    public int MarkId { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public int SubjectId { get; set; }
    public string SubjectName { get; set; } = "";
    public int Score { get; set; }
    public int EnteredBy { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class MarkRequest
{
    public int StudentId { get; set; }
    public int SubjectId { get; set; }
    public int Score { get; set; }
    public int EnteredBy { get; set; }
}