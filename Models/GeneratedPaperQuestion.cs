using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class GeneratedPaperQuestion
    {
        public int GeneratedPaperId { get; set; }

        public int QuestionId { get; set; }

        [Required]
        [StringLength(100)]
        public string Section { get; set; } = string.Empty;

        [Required]
        public int DisplayOrder { get; set; }

        public int MarksPerQuestion { get; set; }

        // Navigation
        public GeneratedPaper? GeneratedPaper { get; set; }
        public Question? Question { get; set; }
    }
}
