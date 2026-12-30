using System.ComponentModel.DataAnnotations;
using SQLite;

namespace Milestone1.Models;

public enum ComponentType
{
    Coursework,
    PracticalExam,
    GroupCoursework,
    UnseenExam,
    Other
}

/// <summary>One assessed part of a subject. Names are unique inside a subject.</summary>
public class AssessmentComponent
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed(Name = "UX_Component_Subject_Name", Order = 1, Unique = true)]
    public int SubjectId { get; set; }

    [Indexed(Name = "UX_Component_Subject_Name", Order = 2, Unique = true)]
    [Collation("NOCASE")]
    [Required(ErrorMessage = "Enter the component name.")]
    [StringLength(60)]
    public string Name { get; set; } = string.Empty;

    public ComponentType Type { get; set; } = ComponentType.Coursework;

    [Range(1, 1000, ErrorMessage = "Maximum marks must be from 1 to 1000.")]
    public double MaxMarks { get; set; } = 100;

    [Range(0.01, 100, ErrorMessage = "Weighting must be more than 0 and not more than 100.")]
    public double Weighting { get; set; }
}