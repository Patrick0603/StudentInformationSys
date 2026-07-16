using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models.ViewModels
{
    public class GeneratedQuestionViewModel
    {
        public int QuestionBankId { get; set; }
        public string? SubjectName { get; set; }
        public string? SemesterName { get; set; }
        public string GenerationMode { get; set; } = "Topic";
        public string? Topic { get; set; }
        public string? ExtractedText { get; set; }
        public string? BTLevel { get; set; }
        public string? Difficulty { get; set; }
        public string QuestionType { get; set; } = "All";
        public int? SyllabusUnitId { get; set; }
        public List<GeneratedQuestionItemViewModel> Questions { get; set; } = new();
    }

    public class GeneratedQuestionItemViewModel
    {
        public bool IsSelected { get; set; } = true;

        [Required]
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

        public string? Option1 { get; set; }
        public string? Option2 { get; set; }
        public string? Option3 { get; set; }
        public string? Option4 { get; set; }

        public int? CorrectOption { get; set; } // 1, 2, 3, or 4

        public string? DiagramPrompt { get; set; }
        public string? DiagramPath { get; set; }
    }
}
