using System;
using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class SyllabusUnit
    {
        public int Id { get; set; }

        [Required]
        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }

        [Required]
        [Display(Name = "Unit Number")]
        [Range(1, 100, ErrorMessage = "Unit number must be between 1 and 100.")]
        public int UnitNumber { get; set; }

        [Required]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters.")]
        public string Title { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ModifiedAt { get; set; }
    }
}
