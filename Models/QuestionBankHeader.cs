using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StudentInformationSys.Models
{
    public class QuestionBankHeader
    {
        [Key]
        public int QuestionBankId { get; set; }

        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public int SubjectId { get; set; }

        [Required]
        public int SemesterId { get; set; }

        [Required]
        public int AcademicYearId { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        public string? CreatedById { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public DateTime? ModifiedDate { get; set; }

        public Subject? Subject { get; set; }
        public Semester? Semester { get; set; }
        public AcademicYear? AcademicYear { get; set; }
        public ApplicationUser? CreatedBy { get; set; }

        public ICollection<Question> Questions { get; set; } = new List<Question>();
    }
}
