using System.ComponentModel.DataAnnotations;
using SQLite;

namespace Milestone1.Models;

/// <summary>A student record. Validation attributes are used by the Blazor form.</summary>
public class Student
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique, Collation("NOCASE")]
    [Required(ErrorMessage = "Enter the student ID.")]
    [StringLength(20, ErrorMessage = "The student ID can have 20 characters at most.")]
    public string StudentNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the full name.")]
    [StringLength(100, ErrorMessage = "The name can have 100 characters at most.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    public string? Phone { get; set; }

    public DateTime DateOfBirth { get; set; } = DateTime.Today.AddYears(-18);

    [StringLength(200)]
    public string? Address { get; set; }

    [StringLength(100)]
    public string? GuardianName { get; set; }

    [Phone(ErrorMessage = "Enter a valid guardian phone number.")]
    public string? GuardianPhone { get; set; }

    [Indexed]
    [Required(ErrorMessage = "Enter the programme.")]
    public string Programme { get; set; } = string.Empty;

    [Range(1, 12, ErrorMessage = "The semester must be from 1 to 12.")]
    public int Semester { get; set; } = 1;

    public string? ClassName { get; set; }

    public DateTime EnrolmentDate { get; set; } = DateTime.Today;

    public string? PhotoFileName { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}