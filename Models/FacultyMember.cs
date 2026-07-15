using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class FacultyMember
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required, StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [StringLength(20)]
        public string? EmployeeCode { get; set; }

        [StringLength(150)]
        public string? Email { get; set; }

        [StringLength(20)]
        public string? Phone { get; set; }

        public DateTime? DateOfBirth { get; set; }
        public DateTime? JoiningDate { get; set; }

        [StringLength(500)]
        public string? Address { get; set; }

        [StringLength(200)]
        public string? Qualification { get; set; }

        [StringLength(200)]
        public string? Specialization { get; set; }

        public int? GenderId { get; set; }
        public Gender? Gender { get; set; }

        [Display(Name = "College")]
        public int? CollegeId { get; set; }
        public College? College { get; set; }

        [Display(Name = "Faculty")]
        public int DepartmentId { get; set; }
        public Department? Department { get; set; }

        [Display(Name = "Course")]
        public int? CourseId { get; set; }
        public Course? Course { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public ICollection<Subject> Subjects { get; set; } = new List<Subject>();

        public string FullName => $"{FirstName} {LastName}";
    }
}
