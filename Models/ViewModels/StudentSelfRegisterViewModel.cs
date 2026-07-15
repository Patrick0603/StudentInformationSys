using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models.ViewModels
{
    public class StudentSelfRegisterViewModel
    {
        [Required, StringLength(100)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Middle Name")]
        public string? MiddleName { get; set; }

        [Required, StringLength(100)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required, StringLength(150), EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "Phone")]
        public string? Phone { get; set; }

        [StringLength(20)]
        [Display(Name = "Roll Number")]
        public string? RollNumber { get; set; }

        [StringLength(20)]
        [Display(Name = "Enrollment Number")]
        public string? EnrollmentNumber { get; set; }

        [Display(Name = "College")]
        public int? CollegeId { get; set; }

        [Display(Name = "Course")]
        public int? CourseId { get; set; }

        [Display(Name = "Branch")]
        public int? BranchId { get; set; }

        [Display(Name = "Academic Year")]
        public int? AcademicYearId { get; set; }

        [Display(Name = "Semester")]
        public int? SemesterId { get; set; }

        [Display(Name = "Gender")]
        public int? GenderId { get; set; }
    }
}
