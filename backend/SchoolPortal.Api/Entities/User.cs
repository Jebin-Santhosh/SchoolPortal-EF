using System.ComponentModel.DataAnnotations;

namespace SchoolPortal.Api.Entities;

public class User
{
    public int UserId { get; set; }

    [Required, MaxLength(100)]
    public string FullName { get; set; } = "";

    public DateTime DateOfBirth { get; set; }

    [Required, MaxLength(10)]
    public string Designation { get; set; } = "";

    [Required, MaxLength(150)]
    public string Email { get; set; } = "";

    [Required, MaxLength(255)]
    public string PasswordHash { get; set; } = "";

    [Required, MaxLength(10)]
    public string Status { get; set; } = "";

    public DateTime CreatedAt { get; set; }
    public int? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
}