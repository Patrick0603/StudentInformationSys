using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class AcademicYear
    {
        public int Id { get; set; }

        [Required, StringLength(20)]
        public string Name { get; set; } = string.Empty; // e.g. "2024-2025"

        public int StartYear { get; set; }
        public int EndYear { get; set; }
        public bool IsCurrent { get; set; } = false;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public ICollection<Student> Students { get; set; } = new List<Student>();
    }
}
