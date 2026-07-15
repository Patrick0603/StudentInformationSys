using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
    public class FacultyManagementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public FacultyManagementController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var query = _context.FacultyMembers
                .Include(f => f.Department).ThenInclude(d => d!.College)
                .Include(f => f.Gender)
                .AsQueryable();

            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId != null)
                query = query.Where(f => f.Department!.CollegeId == adminCollegeId);

            return View(await query
                .OrderBy(f => f.FirstName)
                .ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdowns();
            await PopulateUserList();
            return View(new FacultyMember());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FacultyMember model)
        {
            ModelState.Remove("User");
            ModelState.Remove("College");
            ModelState.Remove("Department");
            ModelState.Remove("Gender");

            await SetCollegeFromDepartment(model);

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(model.DepartmentId, model.GenderId);
                await PopulateUserList(model.UserId);
                return View(model);
            }
            model.CreatedAt = DateTime.UtcNow;
            _context.FacultyMembers.Add(model);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(model.UserId))
            {
                var user = await _userManager.FindByIdAsync(model.UserId);
                if (user != null)
                {
                    user.CollegeId = model.CollegeId;
                    await _userManager.UpdateAsync(user);
                }
            }

            TempData["Success"] = "Teacher created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.FacultyMembers.FindAsync(id);
            if (item == null) return NotFound();
            await PopulateDropdowns(item.DepartmentId, item.GenderId);
            await PopulateUserList(item.UserId);
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, FacultyMember model)
        {
            if (id != model.Id) return BadRequest();
            ModelState.Remove("User");
            ModelState.Remove("College");
            ModelState.Remove("Department");
            ModelState.Remove("Gender");

            await SetCollegeFromDepartment(model);

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(model.DepartmentId, model.GenderId);
                await PopulateUserList(model.UserId);
                return View(model);
            }
            model.UpdatedAt = DateTime.UtcNow;
            _context.FacultyMembers.Update(model);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(model.UserId))
            {
                var user = await _userManager.FindByIdAsync(model.UserId);
                if (user != null)
                {
                    user.CollegeId = model.CollegeId;
                    await _userManager.UpdateAsync(user);
                }
            }

            TempData["Success"] = "Teacher updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var item = await _context.FacultyMembers
                .Include(f => f.Department).ThenInclude(d => d!.College)
                .Include(f => f.Gender)
                .Include(f => f.Subjects)
                .Include(f => f.Course)
                .FirstOrDefaultAsync(f => f.Id == id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.FacultyMembers.FindAsync(id);
            if (item == null) return NotFound();

            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId != null)
            {
                var isFromCollege = await _context.FacultyMembers
                    .AnyAsync(f => f.Id == id && f.Department!.CollegeId == adminCollegeId);
                if (!isFromCollege) return Forbid();
            }

            // Dissociate assigned subjects
            var assignedSubjects = await _context.Subjects.Where(s => s.FacultyMemberId == id).ToListAsync();
            foreach (var subject in assignedSubjects)
            {
                subject.FacultyMemberId = null;
            }

            // Delete question banks created by this teacher
            if (!string.IsNullOrEmpty(item.UserId))
            {
                var qbs = await _context.QuestionBankHeaders.Where(q => q.CreatedById == item.UserId).ToListAsync();
                foreach (var qb in qbs)
                {
                    var questions = await _context.Questions.Where(q => q.QuestionBankId == qb.QuestionBankId).ToListAsync();
                    _context.Questions.RemoveRange(questions);
                    _context.QuestionBankHeaders.Remove(qb);
                }
            }

            var userId = item.UserId;

            // Delete faculty member profile first
            _context.FacultyMembers.Remove(item);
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
                        TempData["Error"] = $"Teacher profile was deleted, but failed to delete associated user account: {string.Join(" ", userResult.Errors.Select(e => e.Description))}";
                        return RedirectToAction(nameof(Index));
                    }
                }
            }

            TempData["Success"] = "Teacher deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private async Task SetCollegeFromDepartment(FacultyMember model)
        {
            var department = await _context.Departments
                .Where(d => d.IsActive && d.Id == model.DepartmentId)
                .Select(d => new { d.CollegeId })
                .FirstOrDefaultAsync();

            if (department == null)
            {
                ModelState.AddModelError(nameof(model.DepartmentId), "Select a valid department.");
                return;
            }

            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId != null && department.CollegeId != adminCollegeId)
            {
                ModelState.AddModelError(nameof(model.DepartmentId), "Select a department from your college.");
                return;
            }

            model.CollegeId = department.CollegeId;
        }

        private async Task PopulateDropdowns(int deptId = 0, int? genderId = null)
        {
            var adminCollegeId = await GetAdminCollegeId();
            ViewBag.Departments = await _context.Departments
                .Where(d => d.IsActive && (adminCollegeId == null || d.CollegeId == adminCollegeId))
                .Include(d => d.College)
                .OrderBy(d => d.College!.Name)
                .ThenBy(d => d.Name)
                .Select(d => new SelectListItem
                {
                    Value = d.Id.ToString(),
                    Text = d.College!.Name + " - " + d.Name,
                    Selected = d.Id == deptId
                })
                .ToListAsync();
            ViewBag.Genders = new SelectList(await _context.Genders.Where(g => g.IsActive).ToListAsync(), "Id", "Name", genderId);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(int id, string newPassword, string confirmPassword)
        {
            var item = await _context.FacultyMembers
                .Include(f => f.Department)
                .Include(f => f.User)
                .FirstOrDefaultAsync(f => f.Id == id);
            if (item == null) return NotFound();

            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId != null && item.Department?.CollegeId != adminCollegeId)
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                TempData["Error"] = "Password cannot be empty.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "Passwords do not match.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            if (item.User == null)
            {
                TempData["Error"] = "No user account linked to this teacher.";
                return RedirectToAction(nameof(Edit), new { id });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(item.User);
            var result = await _userManager.ResetPasswordAsync(item.User, token, newPassword);

            if (result.Succeeded)
            {
                TempData["Success"] = "Password reset successfully.";
            }
            else
            {
                TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(Edit), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> AssignSubjects(int id)
        {
            var teacher = await _context.FacultyMembers
                .Include(f => f.Department)
                .FirstOrDefaultAsync(f => f.Id == id);
            if (teacher == null) return NotFound();

            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId != null && teacher.Department?.CollegeId != adminCollegeId)
            {
                return Forbid();
            }

            var subjects = await _context.Subjects
                .Include(s => s.Course)
                .Include(s => s.Semester)
                .Include(s => s.FacultyMember)
                .Where(s => s.DepartmentId == teacher.DepartmentId && s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewBag.Subjects = subjects;
            return View(teacher);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignSubjects(int id, int[]? selectedSubjectIds)
        {
            var teacher = await _context.FacultyMembers
                .Include(f => f.Department)
                .FirstOrDefaultAsync(f => f.Id == id);
            if (teacher == null) return NotFound();

            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId != null && teacher.Department?.CollegeId != adminCollegeId)
            {
                return Forbid();
            }

            selectedSubjectIds ??= Array.Empty<int>();

            var subjects = await _context.Subjects
                .Where(s => s.DepartmentId == teacher.DepartmentId && s.IsActive)
                .ToListAsync();

            foreach (var s in subjects)
            {
                if (selectedSubjectIds.Contains(s.Id))
                {
                    s.FacultyMemberId = teacher.Id;
                }
                else if (s.FacultyMemberId == teacher.Id)
                {
                    s.FacultyMemberId = null;
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Subject assignments updated successfully.";
            return RedirectToAction(nameof(Details), new { id = teacher.Id });
        }

        private async Task<int?> GetAdminCollegeId()
        {
            if (!User.IsInRole("Admin") || User.IsInRole("SuperAdmin")) return null;

            var user = await _userManager.GetUserAsync(User);
            return user?.CollegeId ?? 0;
        }

        private async Task PopulateUserList(string? selectedId = null)
        {
            var facultyRole = await _userManager.GetUsersInRoleAsync("Faculty");
            var linkedUserIds = await _context.FacultyMembers
                .Select(f => f.UserId)
                .ToListAsync();
            ViewBag.Users = new SelectList(
                facultyRole
                    .Where(u => u.Id == selectedId || !linkedUserIds.Contains(u.Id))
                    .Select(u => new { u.Id, Name = u.FullName + " (" + u.Email + ")" }),
                "Id", "Name", selectedId);
        }
    }
}
