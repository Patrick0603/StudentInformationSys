using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentInformationSys.Authentication;
using StudentInformationSys.Models.DTOs;
using StudentInformationSys.Services.Api;

namespace StudentInformationSys.Controllers.Api.v1
{
    [ApiController]
    [Route("api/v1/students")]
    [Authorize(AuthenticationSchemes = ApiKeyAuthenticationOptions.DefaultScheme)]
    [Produces("application/json")]
    public class StudentsApiController : ControllerBase
    {
        private readonly IStudentApiService _studentApiService;
        private readonly ILogger<StudentsApiController> _logger;

        public StudentsApiController(IStudentApiService studentApiService, ILogger<StudentsApiController> logger)
        {
            _studentApiService = studentApiService;
            _logger = logger;
        }

        /// <summary>
        /// Retrieve student details by Enrollment Number (PRN)
        /// </summary>
        /// <param name="enrollmentNumber">Unique Student Enrollment Number</param>
        /// <returns>StudentResponseDto</returns>
        [HttpGet("{enrollmentNumber}")]
        [ProducesResponseType(typeof(StudentResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetByEnrollment([FromRoute] string enrollmentNumber)
        {
            if (string.IsNullOrWhiteSpace(enrollmentNumber))
            {
                return Problem(
                    detail: "Enrollment Number parameter cannot be empty.",
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Bad Request");
            }

            var student = await _studentApiService.GetStudentByEnrollmentAsync(enrollmentNumber);

            if (student == null)
            {
                return Problem(
                    detail: $"No active student found with Enrollment Number '{enrollmentNumber}'.",
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Student Not Found");
            }

            _logger.LogInformation("API successfully fetched student details for Enrollment Number: {EnrollmentNumber}", enrollmentNumber);
            return Ok(student);
        }
    }
}
