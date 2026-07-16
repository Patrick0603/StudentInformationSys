using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StudentInformationSys.Models
{
    public class Question
    {
        [Key]
        public int QuestionId { get; set; }

        [Required]
        public int QuestionBankId { get; set; }

        [Required]
        [StringLength(20)]
        public string QuestionType { get; set; } = "Text"; // Text, MCQ

        [StringLength(100)]
        public string? Unit { get; set; }


        [StringLength(20)]
        public string? BTLevel { get; set; }

        [StringLength(20)]
        public string? Difficulty { get; set; }

        [Required]
        public string QuestionText { get; set; } = string.Empty;

        // MCQ-specific fields
        public string? Option1 { get; set; }
        public string? Option2 { get; set; }
        public string? Option3 { get; set; }
        public string? Option4 { get; set; }
        public int? CorrectOption { get; set; } // 1, 2, 3, or 4

        public string? CreatedById { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public DateTime? ModifiedDate { get; set; }

        public bool IsActive { get; set; } = true;

        public int? SyllabusUnitId { get; set; }
        public SyllabusUnit? SyllabusUnit { get; set; }

        [StringLength(500)]
        public string? DiagramPath { get; set; }

        public QuestionBankHeader? QuestionBank { get; set; }
        public ApplicationUser? CreatedBy { get; set; }
    }
}
