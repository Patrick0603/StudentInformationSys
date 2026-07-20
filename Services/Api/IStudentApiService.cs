using StudentInformationSys.Models.DTOs;

namespace StudentInformationSys.Services.Api
{
    public interface IStudentApiService
    {
        Task<StudentResponseDto?> GetStudentByEnrollmentAsync(string enrollmentNumber);
    }
}
