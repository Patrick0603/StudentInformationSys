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
    public class SubjectController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly HierarchyValidationService _hierarchyValidation;
        public SubjectController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, HierarchyValidationService hierarchyValidation)
        {
            _context = context;
            _userManager = userManager;
            _hierarchyValidation = hierarchyValidation;
        }

        public async Task<IActionResult> Index()
        {
            var adminCollegeId = await GetAdminCollegeId();
            var query = _context.Subjects
                .Include(s => s.Course)
                .Include(s => s.Branch)
                .Include(s => s.Semester)
                .Include(s => s.FacultyMember)
                .AsQueryable();

            if (adminCollegeId != null)
            {
                query = query.Where(s => s.Department!.CollegeId == adminCollegeId);
            }

            return View(await query
                .OrderBy(s => s.Name)
                .ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var adminCollegeId = await GetAdminCollegeId();
            await PopulateDropdowns(adminCollegeId);
            return View(new Subject());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Subject model)
        {
            ModelState.Remove("Course");
            ModelState.Remove("Branch");
            ModelState.Remove("Semester");
            ModelState.Remove("FacultyMember");

            await SetDepartmentFromCourse(model);

            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId != null)
            {
                var isFromCollege = await _context.Courses
                    .AnyAsync(c => c.Id == model.CourseId && c.Department!.CollegeId == adminCollegeId);
                if (!isFromCollege)
                {
                    ModelState.AddModelError(nameof(model.CourseId), "Select a valid course from your college.");
                }
            }

            var hierarchyError = await _hierarchyValidation.ValidateSubjectAsync(model.CourseId, model.BranchId, model.SemesterId, model.FacultyMemberId, model.DepartmentId);
            if (hierarchyError != null)
            {
                if (hierarchyError.Contains("Teacher"))
                    ModelState.AddModelError(nameof(model.FacultyMemberId), hierarchyError);
                else
                    ModelState.AddModelError(string.Empty, hierarchyError);
            }

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(adminCollegeId, model.CourseId, model.BranchId, model.SemesterId, model.FacultyMemberId);
                return View(model);
            }
            _context.Subjects.Add(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Subject created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.Subjects.Include(s => s.Department).FirstOrDefaultAsync(s => s.Id == id);
            if (item == null) return NotFound();

            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId != null && item.Department?.CollegeId != adminCollegeId)
            {
                return Forbid();
            }

            await PopulateDropdowns(adminCollegeId, item.CourseId, item.BranchId, item.SemesterId, item.FacultyMemberId);
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Subject model)
        {
            if (id != model.Id) return BadRequest();

            var existing = await _context.Subjects.Include(s => s.Department).FirstOrDefaultAsync(s => s.Id == id);
            if (existing == null) return NotFound();

            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId != null && existing.Department?.CollegeId != adminCollegeId)
            {
                return Forbid();
            }

            ModelState.Remove("Course");
            ModelState.Remove("Branch");
            ModelState.Remove("Semester");
            ModelState.Remove("FacultyMember");

            await SetDepartmentFromCourse(model);

            if (adminCollegeId != null)
            {
                var isFromCollege = await _context.Courses
                    .AnyAsync(c => c.Id == model.CourseId && c.Department!.CollegeId == adminCollegeId);
                if (!isFromCollege)
                {
                    ModelState.AddModelError(nameof(model.CourseId), "Select a valid course from your college.");
                }
            }

            var hierarchyError = await _hierarchyValidation.ValidateSubjectAsync(model.CourseId, model.BranchId, model.SemesterId, model.FacultyMemberId, model.DepartmentId);
            if (hierarchyError != null)
            {
                if (hierarchyError.Contains("Teacher"))
                    ModelState.AddModelError(nameof(model.FacultyMemberId), hierarchyError);
                else
                    ModelState.AddModelError(string.Empty, hierarchyError);
            }

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns(adminCollegeId, model.CourseId, model.BranchId, model.SemesterId, model.FacultyMemberId);
                return View(model);
            }

            existing.Name = model.Name;
            existing.Code = model.Code;
            existing.Credits = model.Credits;
            existing.Description = model.Description;
            existing.CourseId = model.CourseId;
            existing.BranchId = model.BranchId;
            existing.SemesterId = model.SemesterId;
            existing.DepartmentId = model.DepartmentId;
            existing.FacultyMemberId = model.FacultyMemberId;
            existing.IsActive = model.IsActive;

            _context.Subjects.Update(existing);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Subject updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Subjects.Include(s => s.Department).FirstOrDefaultAsync(s => s.Id == id);
            if (item == null) return NotFound();

            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId != null && item.Department?.CollegeId != adminCollegeId)
            {
                return Forbid();
            }

            var qbs = await _context.QuestionBankHeaders.Where(q => q.SubjectId == id).ToListAsync();
            foreach (var qb in qbs)
            {
                var questions = await _context.Questions.Where(q => q.QuestionBankId == qb.QuestionBankId).ToListAsync();
                _context.Questions.RemoveRange(questions);
                _context.QuestionBankHeaders.Remove(qb);
            }

            _context.Subjects.Remove(item);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Subject and all associated Question Banks/Questions deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdowns(int? adminCollegeId, int courseId = 0, int? branchId = null, int semId = 0, int? facultyId = null)
        {
            var coursesQuery = _context.Courses.Where(c => c.IsActive);
            var branchesQuery = _context.Branches.Where(b => b.IsActive);
            var teachersQuery = _context.FacultyMembers.Where(f => f.IsActive);

            if (adminCollegeId != null)
            {
                coursesQuery = coursesQuery.Where(c => c.Department!.CollegeId == adminCollegeId);
                branchesQuery = branchesQuery.Where(b => b.Course!.Department!.CollegeId == adminCollegeId);
                teachersQuery = teachersQuery.Where(f => f.Department!.CollegeId == adminCollegeId);
            }

            ViewBag.Courses      = new SelectList(await coursesQuery.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", courseId);
            ViewBag.Branches     = new SelectList(await branchesQuery.OrderBy(b => b.Name).ToListAsync(), "Id", "Name", branchId);
            ViewBag.Semesters    = new SelectList(await _context.Semesters.Where(s => s.IsActive && s.SemesterNumber >= 1 && s.SemesterNumber <= 9).OrderBy(s => s.SemesterNumber).ToListAsync(), "Id", "Name", semId);
            ViewBag.FacultyMembers = new SelectList(
                await teachersQuery
                    .Select(f => new { f.Id, Name = f.FirstName + " " + f.LastName })
                    .ToListAsync(),
                "Id", "Name", facultyId);
        }

        private async Task SetDepartmentFromCourse(Subject model)
        {
            var departmentId = await _context.Courses
                .Where(c => c.IsActive && c.Id == model.CourseId)
                .Select(c => (int?)c.DepartmentId)
                .FirstOrDefaultAsync();

            if (departmentId == null)
            {
                ModelState.AddModelError(nameof(model.CourseId), "Select a valid course.");
                return;
            }

            model.DepartmentId = departmentId.Value;
        }

        private async Task<int?> GetAdminCollegeId()
        {
            if (!User.IsInRole("Admin") || User.IsInRole("SuperAdmin")) return null;

            var user = await _userManager.GetUserAsync(User);
            return user?.CollegeId ?? 0;
        }
    }
}
