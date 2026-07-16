using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class PaperPatternSection
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PaperPatternId { get; set; }

        [Required]
        [StringLength(100)]
        public string SectionName { get; set; } = string.Empty;

        [Required]
        [Range(1, 100)]
        public int QuestionCount { get; set; }

        [Required]
        [Range(1, 100)]
        public int AttemptQuestions { get; set; } = 1;

        [Required]
        [Range(1, 100)]
        public int MarksPerQuestion { get; set; }

        [Required]
        [StringLength(20)]
        public string QuestionType { get; set; } = "All"; // MCQ, Text, All

        [StringLength(200)]
        public string? BTLevelDistribution { get; set; }

        [StringLength(200)]
        public string? DifficultyDistribution { get; set; }

        [StringLength(500)]
        public string? SyllabusUnitIds { get; set; }

        // Navigation properties
        public PaperPattern? PaperPattern { get; set; }
    }
}
