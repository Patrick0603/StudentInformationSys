using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using StudentInformationSys.Models.ViewModels;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "Faculty")]
    public class FacultyController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public FacultyController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ── Dashboard ────────────────────────────────────────────
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            var profile = await _context.FacultyMembers
                .Include(f => f.Department).ThenInclude(d => d!.College)
                .Include(f => f.Gender)
                .Include(f => f.Course)
                .FirstOrDefaultAsync(f => f.UserId == user!.Id);

            var subjects = profile != null
                ? await _context.Subjects
                    .Include(s => s.Course)
                    .Include(s => s.Semester)
                    .Where(s => s.FacultyMemberId == profile.Id && s.IsActive)
                    .ToListAsync()
                : new List<Subject>();

            var vm = new DashboardViewModel
            {
                FacultyProfile   = profile,
                AssignedSubjects = subjects
            };
            return View(vm);
        }

        // ── Profile (view) ───────────────────────────────────────
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            var profile = await _context.FacultyMembers
                .Include(f => f.Department).ThenInclude(d => d!.College)
                .Include(f => f.Gender)
                .Include(f => f.Course)
                .FirstOrDefaultAsync(f => f.UserId == user!.Id);

            if (profile == null)
                return RedirectToAction(nameof(EditProfile));

            return View(profile);
        }

        // ── Edit Profile ─────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            var profile = await _context.FacultyMembers
                              .FirstOrDefaultAsync(f => f.UserId == user!.Id)
                          ?? new FacultyMember { UserId = user!.Id };

            await PopulateDropdowns(profile.DepartmentId, profile.GenderId);
            return View(profile);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(FacultyMember model)
        {
            var user = await _userManager.GetUserAsync(User);
            model.UserId = user!.Id;

            ModelState.Remove("User");
            ModelState.Remove("Department");
            ModelState.Remove("Gender");

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(model.DepartmentId, model.GenderId);
                return View(model);
            }

            var department = await _context.Departments.FindAsync(model.DepartmentId);
            var collegeId = department?.CollegeId;

            var existing = await _context.FacultyMembers.FirstOrDefaultAsync(f => f.UserId == user.Id);
            if (existing == null)
            {
                model.CollegeId = collegeId;
                model.CreatedAt = DateTime.UtcNow;
                _context.FacultyMembers.Add(model);
            }
            else
            {
                existing.FirstName      = model.FirstName;
                existing.LastName       = model.LastName;
                existing.Phone          = model.Phone;
                existing.Address        = model.Address;
                existing.Qualification  = model.Qualification;
                existing.Specialization = model.Specialization;
                existing.DateOfBirth    = model.DateOfBirth;
                existing.GenderId       = model.GenderId;
                existing.DepartmentId   = model.DepartmentId;
                existing.CollegeId      = collegeId;
                existing.UpdatedAt      = DateTime.UtcNow;
                _context.FacultyMembers.Update(existing);
            }

            await _context.SaveChangesAsync();

            if (collegeId != null && user.CollegeId != collegeId)
            {
                user.CollegeId = collegeId;
                await _userManager.UpdateAsync(user);
            }

            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Profile));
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

        // ── Helpers ──────────────────────────────────────────────
        private async Task PopulateDropdowns(int deptId = 0, int? genderId = null)
        {
            ViewBag.Departments  = new SelectList(await _context.Departments.Where(d => d.IsActive).OrderBy(d => d.Name).ToListAsync(), "Id", "Name", deptId);
            ViewBag.Genders      = new SelectList(await _context.Genders.Where(g => g.IsActive).ToListAsync(), "Id", "Name", genderId);
        }
    }
}
