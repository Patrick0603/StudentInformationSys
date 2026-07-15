using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using StudentInformationSys.Models.ViewModels;


namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context     = context;
            _userManager = userManager;
        }

        // ── Dashboard ─────────────────────────────────────────────
        public async Task<IActionResult> Index()
        {
            var adminCollegeId = await GetAdminCollegeId();

            var facultyUsers = await _userManager.GetUsersInRoleAsync("Faculty");
            var studentUsers = await _userManager.GetUsersInRoleAsync("Student");

            var allUsersQuery = _userManager.Users.AsQueryable();
            if (adminCollegeId != null)
            {
                allUsersQuery = allUsersQuery.Where(u => u.CollegeId == adminCollegeId);
            }

            var allUsers = await allUsersQuery
                .OrderByDescending(u => u.CreatedAt)
                .Take(8)
                .ToListAsync();

            var recentRows = new List<RecentUserRow>();
            foreach (var u in allUsers)
            {
                var roles = await _userManager.GetRolesAsync(u);
                recentRows.Add(new RecentUserRow
                {
                    FullName  = u.FullName,
                    Email     = u.Email ?? string.Empty,
                    Role      = roles.FirstOrDefault() == "Faculty" ? "Teacher" : roles.FirstOrDefault() ?? "—",
                    IsActive  = u.IsActive,
                    CreatedAt = u.CreatedAt
                });
            }

            var studentsQuery = _context.Students.AsQueryable();
            var facultyQuery = _context.FacultyMembers.AsQueryable();
            var coursesQuery = _context.Courses.AsQueryable();
            var subjectsQuery = _context.Subjects.AsQueryable();
            var departmentsQuery = _context.Departments.AsQueryable();
            var collegesQuery = _context.Colleges.AsQueryable();
            var usersQuery = _userManager.Users.AsQueryable();

            if (adminCollegeId != null)
            {
                studentsQuery = studentsQuery.Where(s => s.Course!.Department!.CollegeId == adminCollegeId);
                facultyQuery = facultyQuery.Where(f => f.CollegeId == adminCollegeId);
                coursesQuery = coursesQuery.Where(c => c.Department!.CollegeId == adminCollegeId);
                subjectsQuery = subjectsQuery.Where(s => s.Department!.CollegeId == adminCollegeId);
                departmentsQuery = departmentsQuery.Where(d => d.CollegeId == adminCollegeId);
                collegesQuery = collegesQuery.Where(c => c.Id == adminCollegeId);
                usersQuery = usersQuery.Where(u => u.CollegeId == adminCollegeId);
            }

            int totalFacultyUsers = adminCollegeId != null 
                ? facultyUsers.Count(u => u.CollegeId == adminCollegeId) 
                : facultyUsers.Count;

            int totalStudentUsers = adminCollegeId != null 
                ? studentUsers.Count(u => u.CollegeId == adminCollegeId) 
                : studentUsers.Count;

            var vm = new DashboardViewModel
            {
                TotalStudents      = await studentsQuery.CountAsync(),
                TotalFaculty       = await facultyQuery.CountAsync(),
                TotalCourses       = await coursesQuery.CountAsync(),
                TotalSubjects      = await subjectsQuery.CountAsync(),
                TotalDepartments   = await departmentsQuery.CountAsync(),
                TotalColleges      = await collegesQuery.CountAsync(),
                TotalAcademicYears = await _context.AcademicYears.CountAsync(),
                TotalSemesters     = await _context.Semesters.CountAsync(),
                TotalUsers         = await usersQuery.CountAsync(),

                ActiveStudents    = await studentsQuery.CountAsync(s => s.IsActive),
                InactiveStudents  = await studentsQuery.CountAsync(s => !s.IsActive),
                ActiveFaculty     = await facultyQuery.CountAsync(f => f.IsActive),
                InactiveFaculty   = await facultyQuery.CountAsync(f => !f.IsActive),
                ActiveCourses     = await coursesQuery.CountAsync(c => c.IsActive),
                ActiveSubjects    = await subjectsQuery.CountAsync(s => s.IsActive),

                TotalFacultyUsers = totalFacultyUsers,
                TotalStudentUsers = totalStudentUsers,
                ActiveUsers       = await usersQuery.CountAsync(u => u.IsActive),
                InactiveUsers     = await usersQuery.CountAsync(u => !u.IsActive),

                RecentUsers = recentRows
            };

            return View(vm);
        }

        private async Task<int?> GetAdminCollegeId()
        {
            // SuperAdmin and GlobalAdmin see all colleges
            if (User.IsInRole("SuperAdmin") || User.IsInRole("GlobalAdmin")) return null;

            var user = await _userManager.GetUserAsync(User);
            return user?.CollegeId ?? 0;
        }

    }
}
