using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class GeneratedPaper
    {
        [Key]
        public int Id { get; set; }

        public int? PatternId { get; set; }

        [Required]
        [StringLength(200)]
        public string PaperName { get; set; } = string.Empty;

        [Required]
        public int SubjectId { get; set; }

        [Required]
        public int SemesterId { get; set; }

        [Required]
        public int AcademicYearId { get; set; }

        [Required]
        public int TotalMarks { get; set; }

        [Required]
        public int DurationMinutes { get; set; }

        [StringLength(100)]
        public string? ClassYear { get; set; }

        [StringLength(100)]
        public string? Regulation { get; set; }

        public string? ExamDateString { get; set; }

        [StringLength(50)]
        public string? SetName { get; set; }

        public DateTime GeneratedDate { get; set; } = DateTime.Now;

        public string? GeneratedById { get; set; }

        [Required]
        [StringLength(500)]
        public string PDFPath { get; set; } = string.Empty;

        // Navigation
        public PaperPattern? Pattern { get; set; }
        public Subject? Subject { get; set; }
        public Semester? Semester { get; set; }
        public AcademicYear? AcademicYear { get; set; }
        public ApplicationUser? GeneratedBy { get; set; }

        public ICollection<GeneratedPaperQuestion> Questions { get; set; } = new List<GeneratedPaperQuestion>();
    }
}
