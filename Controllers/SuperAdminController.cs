using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using StudentInformationSys.Models.ViewModels;


namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "SuperAdmin")]
    public class SuperAdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public SuperAdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context     = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<IActionResult> Index()
        {
            // Role-based user counts
            var adminUsers   = await _userManager.GetUsersInRoleAsync("Admin");
            var facultyUsers = await _userManager.GetUsersInRoleAsync("Faculty");
            var studentUsers = await _userManager.GetUsersInRoleAsync("Student");

            // Recent 8 users (newest first)
            var allUsers = await _userManager.Users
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

            var vm = new DashboardViewModel
            {
                // Totals
                TotalStudents     = await _context.Students.CountAsync(),
                TotalFaculty      = await _context.FacultyMembers.CountAsync(),
                TotalCourses      = await _context.Courses.CountAsync(),
                TotalSubjects     = await _context.Subjects.CountAsync(),
                TotalDepartments  = await _context.Departments.CountAsync(),
                TotalColleges     = await _context.Colleges.CountAsync(),
                TotalAcademicYears = await _context.AcademicYears.CountAsync(),
                TotalSemesters    = await _context.Semesters.CountAsync(),
                TotalUsers        = await _userManager.Users.CountAsync(),

                // KPIs
                ActiveStudents    = await _context.Students.CountAsync(s => s.IsActive),
                InactiveStudents  = await _context.Students.CountAsync(s => !s.IsActive),
                ActiveFaculty     = await _context.FacultyMembers.CountAsync(f => f.IsActive),
                InactiveFaculty   = await _context.FacultyMembers.CountAsync(f => !f.IsActive),
                ActiveCourses     = await _context.Courses.CountAsync(c => c.IsActive),
                ActiveSubjects    = await _context.Subjects.CountAsync(s => s.IsActive),

                // Role breakdown
                TotalAdmins       = adminUsers.Count,
                TotalFacultyUsers = facultyUsers.Count,
                TotalStudentUsers = studentUsers.Count,
                ActiveUsers       = await _userManager.Users.CountAsync(u => u.IsActive),
                InactiveUsers     = await _userManager.Users.CountAsync(u => !u.IsActive),

                RecentUsers = recentRows
            };

            return View(vm);
        }

        // ── User Management ───────────────────────────────────────
        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users.ToListAsync();
            var vmList = new List<UserManagementViewModel>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                vmList.Add(new UserManagementViewModel
                {
                    Id        = user.Id,
                    FullName  = user.FullName,
                    Email     = user.Email ?? string.Empty,
                    Role      = roles.FirstOrDefault() == "Faculty" ? "Teacher" : roles.FirstOrDefault() ?? "—",
                    IsActive  = user.IsActive,
                    CreatedAt = user.CreatedAt
                });
            }
            return View(vmList);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserActive(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();
            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);
            TempData["Success"] = $"User '{user.FullName}' status updated.";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser?.Id == id)
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Users));
            }

            await _userManager.DeleteAsync(user);
            TempData["Success"] = "User deleted.";
            return RedirectToAction(nameof(Users));
        }

    }
}
