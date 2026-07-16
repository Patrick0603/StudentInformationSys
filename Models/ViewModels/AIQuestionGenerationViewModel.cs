using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models.ViewModels
{
    public class AIQuestionGenerationViewModel
    {
        [Required(ErrorMessage = "Please select a Question Bank.")]
        [Display(Name = "Question Bank")]
        public int QuestionBankId { get; set; }

        [Display(Name = "Generation Mode")]
        public string GenerationMode { get; set; } = "Topic"; // "Topic" or "Document"

        [Display(Name = "Upload Document")]
        public IFormFile? Document { get; set; }

        [Display(Name = "Topic")]
        [StringLength(200, ErrorMessage = "Topic cannot exceed 200 characters.")]
        public string? Topic { get; set; }

        [Display(Name = "BT Level")]
        public string? BTLevel { get; set; } = "BT1";

        [Display(Name = "Difficulty")]
        public string? Difficulty { get; set; } = "Medium";

        [Required]
        [Range(1, 6, ErrorMessage = "Number of questions must be between 1 and 6.")]
        [Display(Name = "Number of Questions")]
        public int NumQuestions { get; set; } = 5;

        [Required]
        [Display(Name = "Question Type")]
        public string QuestionType { get; set; } = "All"; // All, Text, MCQ

        public string? ExtractedText { get; set; }

        public int? SyllabusUnitId { get; set; }

        [Display(Name = "Generate diagram-based questions (with visual schematic)")]
        public bool GenerateDiagramQuestions { get; set; }
    }
}
