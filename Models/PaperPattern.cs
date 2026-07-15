using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StudentInformationSys.Models
{
    public class PaperPattern
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public int DepartmentId { get; set; }

        [Required]
        public int CourseId { get; set; }

        [Required]
        public int SubjectId { get; set; }

        [Required]
        public int SemesterId { get; set; }

        [Required]
        [StringLength(50)]
        public string ExamType { get; set; } = "Mid-Term";

        [Required]
        [Range(1, 1000)]
        public int TotalMarks { get; set; }

        [Required]
        [Range(1, 480)]
        public int DurationMinutes { get; set; }

        [StringLength(100)]
        public string? ClassYear { get; set; }

        [StringLength(100)]
        public string? Regulation { get; set; }

        public string? CreatedById { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public Department? Department { get; set; }
        public Course? Course { get; set; }
        public Subject? Subject { get; set; }
        public Semester? Semester { get; set; }
        public ApplicationUser? CreatedBy { get; set; }

        public ICollection<PaperPatternSection> Sections { get; set; } = new List<PaperPatternSection>();
    }
}
