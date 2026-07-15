using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class Student
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required, StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [StringLength(100)]
        public string? MiddleName { get; set; }

        [Required, StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [StringLength(20)]
        public string? RollNumber { get; set; }

        [StringLength(20)]
        public string? EnrollmentNumber { get; set; }

        [StringLength(150)]
        public string? Email { get; set; }

        [StringLength(20)]
        public string? Phone { get; set; }

        public DateTime? DateOfBirth { get; set; }

        [StringLength(500)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? GuardianName { get; set; }

        [StringLength(20)]
        public string? GuardianPhone { get; set; }

        public int? GenderId { get; set; }
        public Gender? Gender { get; set; }

        public int? CategoryId { get; set; }
        public Category? Category { get; set; }

        public int? BranchId { get; set; }
        public Branch? Branch { get; set; }

        public int CourseId { get; set; }
        public Course? Course { get; set; }

        public int? SemesterId { get; set; }
        public Semester? Semester { get; set; }

        public int? AcademicYearId { get; set; }
        public AcademicYear? AcademicYear { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public string FullName => string.IsNullOrWhiteSpace(MiddleName)
            ? $"{FirstName} {LastName}"
            : $"{FirstName} {MiddleName} {LastName}";
    }
}
