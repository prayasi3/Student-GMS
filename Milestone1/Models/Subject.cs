using System.ComponentModel.DataAnnotations;
using SQLite;

namespace Milestone1.Models;

public class Subject
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Unique, Collation("NOCASE")]
    [Required(ErrorMessage = "Enter the subject code.")]
    [StringLength(12, ErrorMessage = "The code can have 12 characters at most.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the subject name.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 12, ErrorMessage = "The semester must be from 1 to 12.")]
    public int Semester { get; set; } = 1;

    [Range(1, 60, ErrorMessage = "Credits must be from 1 to 60.")]
    public int Credits { get; set; } = 15;

    [StringLength(300)]
    public string? Description { get; set; }
}