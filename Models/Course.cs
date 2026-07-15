using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class Course
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Code { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public int DurationYears { get; set; } = 4;

        [Display(Name = "Faculty")]
        public int DepartmentId { get; set; }
        public Department? Department { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public ICollection<Student> Students { get; set; } = new List<Student>();
        public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
        public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    }
}