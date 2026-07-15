using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using StudentInformationSys.Models.ViewModels;
using StudentInformationSys.Services;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly HierarchyValidationService _hierarchyValidation;

        public StudentController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, HierarchyValidationService hierarchyValidation)
        {
            _context = context;
            _userManager = userManager;
            _hierarchyValidation = hierarchyValidation;
        }

        // ── Dashboard ────────────────────────────────────────────
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var profile = await _context.Students
                .Include(s => s.Branch).ThenInclude(b => b!.Course).ThenInclude(c => c!.Department).ThenInclude(d => d!.College)
                .Include(s => s.Course)
                .Include(s => s.Semester)
                .Include(s => s.AcademicYear)
                .Include(s => s.Gender)
                .Include(s => s.Category)
                .FirstOrDefaultAsync(s => s.UserId == user!.Id);

            var subjects = new List<Subject>();
            if (profile != null && profile.CourseId > 0 && profile.SemesterId > 0)
            {
                subjects = await _context.Subjects
                    .Include(s => s.FacultyMember)
                    .Include(s => s.Semester)
                    .Where(s => s.CourseId == profile.CourseId
                             && s.SemesterId == profile.SemesterId
                             && s.IsActive)
                    .ToListAsync();
            }

            var vm = new DashboardViewModel
            {
                StudentProfile   = profile,
                EnrolledSubjects = subjects
            };
            return View(vm);
        }

        // ── Profile (view) ───────────────────────────────────────
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            var profile = await _context.Students
                .Include(s => s.Branch).ThenInclude(b => b!.Course).ThenInclude(c => c!.Department).ThenInclude(d => d!.College)
                .Include(s => s.Course)
                .Include(s => s.Semester)
                .Include(s => s.AcademicYear)
                .Include(s => s.Gender)
                .Include(s => s.Category)
                .FirstOrDefaultAsync(s => s.UserId == user!.Id);

            if (profile == null)
                return RedirectToAction(nameof(EditProfile));

            return View(profile);
        }

        // ── Edit Profile ─────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            var profile = await _context.Students
                              .FirstOrDefaultAsync(s => s.UserId == user!.Id)
                          ?? new Student { UserId = user!.Id };

            await PopulateDropdowns(profile);
            return View(profile);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(Student model)
        {
            var user = await _userManager.GetUserAsync(User);
            model.UserId = user!.Id;

            ModelState.Remove("User");
            ModelState.Remove("Gender");
            ModelState.Remove("Category");
            ModelState.Remove("Course");
            ModelState.Remove("Branch");
            ModelState.Remove("Semester");
            ModelState.Remove("AcademicYear");

            var hierarchyError = await _hierarchyValidation.ValidateStudentAsync(model.CourseId, model.BranchId, model.SemesterId, model.AcademicYearId);
            if (hierarchyError != null) ModelState.AddModelError(string.Empty, hierarchyError);

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(model);
                return View(model);
            }

            var existing = await _context.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (existing == null)
            {
                model.CreatedAt = DateTime.UtcNow;
                _context.Students.Add(model);
            }
            else
            {
                existing.FirstName      = model.FirstName;
                existing.LastName       = model.LastName;
                existing.Phone          = model.Phone;
                existing.Address        = model.Address;
                existing.DateOfBirth    = model.DateOfBirth;
                existing.GuardianName   = model.GuardianName;
                existing.GuardianPhone  = model.GuardianPhone;
                existing.GenderId       = model.GenderId;
                existing.CategoryId     = model.CategoryId;
                existing.BranchId       = model.BranchId;
                existing.CourseId       = model.CourseId;
                existing.SemesterId     = model.SemesterId;
                existing.AcademicYearId = model.AcademicYearId;
                existing.UpdatedAt      = DateTime.UtcNow;
                _context.Students.Update(existing);
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Profile));
        }

        // ── Courses (branch-wise) ─────────────────────────────────
        public async Task<IActionResult> Courses()
        {
            var user = await _userManager.GetUserAsync(User);
            var profile = await _context.Students
                .Include(s => s.Branch).ThenInclude(b => b!.Course).ThenInclude(c => c!.Department).ThenInclude(d => d!.College)
                .FirstOrDefaultAsync(s => s.UserId == user!.Id);

            // Build course list
            IQueryable<Course> query = _context.Courses
                .Include(c => c.Department).ThenInclude(d => d!.College)
                .Where(c => c.IsActive);

            if (profile?.BranchId > 0)
                query = query.Where(c => c.Id == profile.Branch!.CourseId);

            var courses = await query.OrderBy(c => c.Department!.Name).ThenBy(c => c.Name).ToListAsync();

            // Group by department for display
            ViewBag.Grouped = courses
                .GroupBy(c => c.Department?.Name ?? "—")
                .ToDictionary(g => g.Key, g => g.ToList());

            ViewBag.StudentBranch = profile?.Branch?.Name;
            return View(courses);
        }

        // ── Subjects (branch-wise) ────────────────────────────────
        public async Task<IActionResult> Subjects()
        {
            var user = await _userManager.GetUserAsync(User);
            var profile = await _context.Students
                .Include(s => s.Branch).ThenInclude(b => b!.Course)
                .FirstOrDefaultAsync(s => s.UserId == user!.Id);

            IQueryable<Subject> query = _context.Subjects
                .Include(s => s.Course)
                .Include(s => s.Branch)
                .Include(s => s.Semester)
                .Include(s => s.FacultyMember)
                .Where(s => s.IsActive);

            // Filter by branch if student has one, otherwise by course
            if (profile?.BranchId > 0)
                query = query.Where(s => s.BranchId == profile.BranchId);
            else if (profile?.CourseId > 0)
                query = query.Where(s => s.CourseId == profile.CourseId);

            var subjects = await query.OrderBy(s => s.Branch!.Name).ThenBy(s => s.Name).ToListAsync();

            ViewBag.Grouped = subjects
                .GroupBy(s => s.Branch?.Name ?? "—")
                .ToDictionary(g => g.Key, g => g.ToList());

            ViewBag.StudentBranch = profile?.Branch?.Name;
            return View(subjects);
        }

        // ── Change Password ──────────────────────────────────────
        [HttpGet]
        public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.GetUserAsync(User);
            var result = await _userManager.ChangePasswordAsync(user!, model.CurrentPassword, model.NewPassword);

            if (result.Succeeded)
            {
                TempData["Success"] = "Password changed successfully.";
                return RedirectToAction(nameof(Profile));
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        // ── AJAX: branches by course ────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetBranchesByCourse(int courseId)
        {
            var branches = await _context.Branches
                .Where(b => b.IsActive && (courseId == 0 || b.CourseId == courseId))
                .OrderBy(b => b.Name)
                .Select(b => new { b.Id, b.Name })
                .ToListAsync();
            return Json(branches);
        }

        // ── Helpers ──────────────────────────────────────────────
        private async Task PopulateDropdowns(Student model)
        {
            ViewBag.Courses       = new SelectList(await _context.Courses.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync(), "Id", "Name", model.CourseId);
            ViewBag.Branches      = new SelectList(await _context.Branches.Where(b => b.IsActive).OrderBy(b => b.Name).ToListAsync(), "Id", "Name", model.BranchId);
            ViewBag.Genders       = new SelectList(await _context.Genders.Where(g => g.IsActive).ToListAsync(), "Id", "Name", model.GenderId);
            ViewBag.Categories    = new SelectList(await _context.Categories.Where(c => c.IsActive).ToListAsync(), "Id", "Name", model.CategoryId);
            ViewBag.Semesters     = new SelectList(await _context.Semesters.Where(s => s.IsActive).OrderBy(s => s.SemesterNumber).ToListAsync(), "Id", "Name", model.SemesterId);
            ViewBag.AcademicYears = new SelectList(await _context.AcademicYears.Where(a => a.IsActive).ToListAsync(), "Id", "Name", model.AcademicYearId);

            // Branches filtered by selected course (all if none selected)
            var branchesQuery = _context.Branches.Where(b => b.IsActive);
            if (model.CourseId > 0)
                branchesQuery = branchesQuery.Where(b => b.CourseId == model.CourseId);
            ViewBag.Branches = new SelectList(await branchesQuery.OrderBy(b => b.Name).ToListAsync(), "Id", "Name", model.BranchId);
        }
    }
}
