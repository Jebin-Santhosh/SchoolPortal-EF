using System.ComponentModel.DataAnnotations;

namespace SchoolPortal.Api.Entities;

public class Subject
{
    public int SubjectId { get; set; }

    [Required, MaxLength(50)]
    public string SubjectName { get; set; } = "";
}