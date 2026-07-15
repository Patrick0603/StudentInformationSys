using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class Department
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Code { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public int CollegeId { get; set; }
        public College? College { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public ICollection<Course> Courses { get; set; } = new List<Course>();
        public ICollection<FacultyMember> FacultyMembers { get; set; } = new List<FacultyMember>();
        public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
    }
}
