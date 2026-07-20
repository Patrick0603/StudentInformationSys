namespace StudentInformationSys.Models.DTOs
{
    public class StudentResponseDto
    {
        public int Id { get; set; }
        public string? EnrollmentNumber { get; set; }
        public string? RollNumber { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Address { get; set; }
        public string? GuardianName { get; set; }
        public string? GuardianPhone { get; set; }
        public string? CourseName { get; set; }
        public string? BranchName { get; set; }
        public string? DepartmentName { get; set; }
        public string? CollegeName { get; set; }
        public string? SemesterName { get; set; }
        public int? SemesterNumber { get; set; }
        public string? AcademicYear { get; set; }
        public string? Gender { get; set; }
        public string? Category { get; set; }
        public bool IsActive { get; set; }
    }
}
