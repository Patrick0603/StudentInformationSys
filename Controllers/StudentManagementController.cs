using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using StudentInformationSys.Services;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
    public class StudentManagementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly HierarchyValidationService _hierarchyValidation;

        public StudentManagementController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, HierarchyValidationService hierarchyValidation)
        {
            _context = context;
            _userManager = userManager;
            _hierarchyValidation = hierarchyValidation;
        }

        public async Task<IActionResult> Index() =>
            View(await _context.Students
                .Include(s => s.Course).ThenInclude(c => c!.Department)
                .Include(s => s.Semester)
                .Include(s => s.AcademicYear)
                .Include(s => s.Gender)
                .Include(s => s.Category)
                .OrderBy(s => s.FirstName)
                .ToListAsync());

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdowns(new Student());
            await PopulateUserList();
            return View(new Student());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Student model)
        {
            ModelState.Remove("User");
            ModelState.Remove("Gender");
            ModelState.Remove("Category");
            ModelState.Remove("Course");
            ModelState.Remove("Semester");
            ModelState.Remove("AcademicYear");

            var hierarchyError = await _hierarchyValidation.ValidateStudentAsync(model.CourseId, model.BranchId, model.SemesterId, model.AcademicYearId);
            if (hierarchyError != null) ModelState.AddModelError(string.Empty, hierarchyError);

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(model);
                await PopulateUserList(model.UserId);
                return View(model);
            }
            model.CreatedAt = DateTime.UtcNow;
            _context.Students.Add(model);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(model.UserId))
            {
                var course = await _context.Courses
                    .Include(c => c.Department)
                    .FirstOrDefaultAsync(c => c.Id == model.CourseId);
                if (course?.Department != null)
                {
                    var user = await _userManager.FindByIdAsync(model.UserId);
                    if (user != null)
                    {
                        user.CollegeId = course.Department.CollegeId;
                        await _userManager.UpdateAsync(user);
                    }
                }
            }

            TempData["Success"] = "Student created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.Students.FindAsync(id);
            if (item == null) return NotFound();
            await PopulateDropdowns(item);
            await PopulateUserList(item.UserId);
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Student model)
        {
            if (id != model.Id) return BadRequest();
            ModelState.Remove("User");
            ModelState.Remove("Gender");
            ModelState.Remove("Category");
            ModelState.Remove("Course");
            ModelState.Remove("Semester");
            ModelState.Remove("AcademicYear");

            var hierarchyError = await _hierarchyValidation.ValidateStudentAsync(model.CourseId, model.BranchId, model.SemesterId, model.AcademicYearId);
            if (hierarchyError != null) ModelState.AddModelError(string.Empty, hierarchyError);

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(model);
                await PopulateUserList(model.UserId);
                return View(model);
            }
            model.UpdatedAt = DateTime.UtcNow;
            _context.Students.Update(model);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(model.UserId))
            {
                var course = await _context.Courses
                    .Include(c => c.Department)
                    .FirstOrDefaultAsync(c => c.Id == model.CourseId);
                if (course?.Department != null)
                {
                    var user = await _userManager.FindByIdAsync(model.UserId);
                    if (user != null)
                    {
                        user.CollegeId = course.Department.CollegeId;
                        await _userManager.UpdateAsync(user);
                    }
                }
            }

            TempData["Success"] = "Student updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var item = await _context.Students
                .Include(s => s.Course).ThenInclude(c => c!.Department).ThenInclude(d => d!.College)
                .Include(s => s.Semester)
                .Include(s => s.AcademicYear)
                .Include(s => s.Gender)
                .Include(s => s.Category)
                .FirstOrDefaultAsync(s => s.Id == id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Students.FindAsync(id);
            if (item == null) return NotFound();

            var userId = item.UserId;

            // Delete student profile first
            _context.Students.Remove(item);
            await _context.SaveChangesAsync();

            // Delete linked user account if it exists
            if (!string.IsNullOrEmpty(userId))
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user != null)
                {
                    var userResult = await _userManager.DeleteAsync(user);
                    if (!userResult.Succeeded)
                    {
                        TempData["Error"] = $"Student profile was deleted, but failed to delete associated user account: {string.Join(" ", userResult.Errors.Select(e => e.Description))}";
                        return RedirectToAction(nameof(Index));
                    }
                }
            }

            TempData["Success"] = "Student deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdowns(Student model)
        {
            ViewBag.Genders       = new SelectList(await _context.Genders.Where(g => g.IsActive).ToListAsync(), "Id", "Name", model.GenderId);
            ViewBag.Categories    = new SelectList(await _context.Categories.Where(c => c.IsActive).ToListAsync(), "Id", "Name", model.CategoryId);
            ViewBag.Courses       = new SelectList(await _context.Courses.Where(c => c.IsActive).ToListAsync(), "Id", "Name", model.CourseId);
            ViewBag.Semesters     = new SelectList(await _context.Semesters.Where(s => s.IsActive).ToListAsync(), "Id", "Name", model.SemesterId);
            ViewBag.AcademicYears = new SelectList(await _context.AcademicYears.Where(a => a.IsActive).ToListAsync(), "Id", "Name", model.AcademicYearId);
        }

        private async Task PopulateUserList(string? selectedId = null)
        {
            var studentRole = await _userManager.GetUsersInRoleAsync("Student");
            ViewBag.Users = new SelectList(
                studentRole.Select(u => new { u.Id, Name = u.FullName + " (" + u.Email + ")" }),
                "Id", "Name", selectedId);
        }
    }
}
