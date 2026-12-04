namespace SchoolPortal.Api.Entities;

public class Mark
{
    public int MarkId { get; set; }
    public int StudentId { get; set; }
    public User Student { get; set; } = null!;
    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
    public int Score { get; set; }
    public int EnteredBy { get; set; }
    public User Teacher { get; set; } = null!;
    public DateTime UpdatedAt { get; set; }

}