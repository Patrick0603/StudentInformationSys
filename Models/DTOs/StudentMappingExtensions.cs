using StudentInformationSys.Models;

namespace StudentInformationSys.Models.DTOs
{
    public static class StudentMappingExtensions
    {
        public static StudentResponseDto ToResponseDto(this Student s)
        {
            return new StudentResponseDto
            {
                Id = s.Id,
                EnrollmentNumber = s.EnrollmentNumber,
                RollNumber = s.RollNumber,
                FullName = s.FullName,
                FirstName = s.FirstName,
                MiddleName = s.MiddleName,
                LastName = s.LastName,
                Email = s.Email,
                Phone = s.Phone,
                DateOfBirth = s.DateOfBirth,
                Address = s.Address,
                GuardianName = s.GuardianName,
                GuardianPhone = s.GuardianPhone,
                CourseName = s.Course?.Name,
                BranchName = s.Branch?.Name,
                DepartmentName = s.Course?.Department?.Name,
                CollegeName = s.Course?.Department?.College?.Name,
                SemesterName = s.Semester?.Name,
                SemesterNumber = s.Semester?.SemesterNumber,
                AcademicYear = s.AcademicYear?.Name,
                Gender = s.Gender?.Name,
                Category = s.Category?.Name,
                IsActive = s.IsActive
            };
        }
    }
}
