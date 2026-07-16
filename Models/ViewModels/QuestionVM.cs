using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace StudentInformationSys.Models.ViewModels
{
    public class QuestionVM
    {
        public int QuestionId { get; set; }

        [Required]
        public int QuestionBankId { get; set; }

        [Required]
        [StringLength(20)]
        public string QuestionType { get; set; } = "Text"; // Text, MCQ

        [StringLength(100)]
        public string? Unit { get; set; }

        public int? SyllabusUnitId { get; set; }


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

        [Display(Name = "Upload Diagram Image")]
        public IFormFile? DiagramFile { get; set; }

        public string? DiagramPath { get; set; }

        public bool RemoveDiagram { get; set; }
    }
}
