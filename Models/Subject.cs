using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class Subject
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Code { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public int Credits { get; set; } = 3;

        public int CourseId { get; set; }
        public Course? Course { get; set; }

        public int? BranchId { get; set; }
        public Branch? Branch { get; set; }

        public int SemesterId { get; set; }
        public Semester? Semester { get; set; }

        [Display(Name = "Faculty")]
        public int DepartmentId { get; set; }
        public Department? Department { get; set; }

        public int? FacultyMemberId { get; set; }
        public FacultyMember? FacultyMember { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<SyllabusUnit> SyllabusUnits { get; set; } = new List<SyllabusUnit>();
    }
}
