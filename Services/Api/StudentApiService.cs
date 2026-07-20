using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models.DTOs;

namespace StudentInformationSys.Services.Api
{
    public class StudentApiService : IStudentApiService
    {
        private readonly ApplicationDbContext _context;

        public StudentApiService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<StudentResponseDto?> GetStudentByEnrollmentAsync(string enrollmentNumber)
        {
            if (string.IsNullOrWhiteSpace(enrollmentNumber)) return null;

            var student = await _context.Students
                .AsNoTracking()
                .Include(s => s.Course).ThenInclude(c => c!.Department).ThenInclude(d => d!.College)
                .Include(s => s.Branch)
                .Include(s => s.Semester)
                .Include(s => s.AcademicYear)
                .Include(s => s.Gender)
                .Include(s => s.Category)
                .FirstOrDefaultAsync(s => s.EnrollmentNumber == enrollmentNumber && s.IsActive);

            return student?.ToResponseDto();
        }
    }
}
