using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "Faculty")]
    public class QuestionBankHeaderController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public QuestionBankHeaderController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(string? searchTerm)
        {
            var userId = _userManager.GetUserId(User);
            var isFaculty = User.IsInRole("Faculty");
            var isAdmin = User.IsInRole("Admin");
            var isSuperAdmin = User.IsInRole("SuperAdmin");

            if (isFaculty)
            {
                var faculty = await _context.FacultyMembers
                    .Include(f => f.Department)
                    .FirstOrDefaultAsync(f => f.UserId == userId);

                if (faculty == null || !faculty.IsActive)
                {
                    TempData["Error"] = "Teacher is inactive or profile does not exist.";
                    return RedirectToAction("AccessDenied", "Account");
                }

                var hasAssignedSubjects = await _context.Subjects
                    .AnyAsync(s => s.FacultyMemberId == faculty.Id && s.IsActive && s.DepartmentId == faculty.DepartmentId);
                ViewBag.HasAssignedSubjects = hasAssignedSubjects;
            }
            else
            {
                ViewBag.HasAssignedSubjects = false;
            }

            var query = _context.QuestionBankHeaders
                .Include(q => q.Subject).ThenInclude(s => s!.Semester)
                .Include(q => q.Subject).ThenInclude(s => s!.FacultyMember)
                .Include(q => q.AcademicYear)
                .Include(q => q.CreatedBy)
                .Include(q => q.Questions)
                .AsQueryable();

            if (isFaculty)
            {
                query = query.Where(q => q.CreatedById == userId);
            }
            else if (isAdmin && !isSuperAdmin)
            {
                var adminUser = await _userManager.GetUserAsync(User);
                var adminCollegeId = adminUser?.CollegeId;
                query = query.Where(q => q.Subject!.Department!.CollegeId == adminCollegeId);
            }
            // SuperAdmin is unfiltered

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(q => q.Name.Contains(searchTerm) || (q.Subject != null && q.Subject.Name.Contains(searchTerm)));
            }

            var model = await query.OrderByDescending(q => q.CreatedDate).ToListAsync();

            ViewBag.SearchTerm = searchTerm;
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            if (!User.IsInRole("Faculty"))
            {
                return Forbid();
            }

            var validation = await GetActiveFacultyAndValidateAsync();
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "Home");
            }

            var faculty = validation.Faculty!;
            var hasAssignedSubjects = await _context.Subjects
                .AnyAsync(s => s.FacultyMemberId == faculty.Id && s.IsActive && s.DepartmentId == faculty.DepartmentId);
            if (!hasAssignedSubjects)
            {
                TempData["Error"] = "No subjects assigned. You cannot create a Question Bank.";
                return RedirectToAction(nameof(Index));
            }

            if (!await PopulateDropdowns()) return RedirectToAction("Index", "Home");
            return View(new QuestionBankHeader());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(QuestionBankHeader model)
        {
            if (!User.IsInRole("Faculty"))
            {
                return Forbid();
            }

            var validation = await GetActiveFacultyAndValidateAsync(subjectId: model.SubjectId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            ModelState.Remove("Subject");
            ModelState.Remove("Semester");
            ModelState.Remove("AcademicYear");

            var userId = _userManager.GetUserId(User);
            var subject = await _context.Subjects.FirstOrDefaultAsync(s => s.Id == model.SubjectId && s.IsActive);
            model.SemesterId = subject!.SemesterId;

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(model);
            }

            model.CreatedById = userId;
            model.CreatedDate = DateTime.Now;
            model.ModifiedDate = DateTime.Now;
            model.IsActive = true;

            _context.QuestionBankHeaders.Add(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Question Bank created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (!User.IsInRole("Faculty"))
            {
                return Forbid();
            }

            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: id);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            var item = await _context.QuestionBankHeaders.FindAsync(id);
            await PopulateDropdowns();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, QuestionBankHeader model)
        {
            if (!User.IsInRole("Faculty"))
            {
                return Forbid();
            }

            if (id != model.QuestionBankId) return BadRequest();

            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: id, subjectId: model.SubjectId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            var item = await _context.QuestionBankHeaders.FindAsync(id);
            var subject = await _context.Subjects.FirstOrDefaultAsync(s => s.Id == model.SubjectId && s.IsActive);

            ModelState.Remove("Subject");
            ModelState.Remove("Semester");
            ModelState.Remove("AcademicYear");

            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(model);
            }

            item!.Name = model.Name;
            item.SubjectId = model.SubjectId;
            item.SemesterId = subject!.SemesterId;
            item.AcademicYearId = model.AcademicYearId;
            item.Description = model.Description;
            item.ModifiedDate = DateTime.Now;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Question Bank updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (!User.IsInRole("Faculty"))
            {
                return Forbid();
            }

            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: id);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            var item = await _context.QuestionBankHeaders.FindAsync(id);
            _context.QuestionBankHeaders.Remove(item!);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Question Bank deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var isFaculty = User.IsInRole("Faculty");
            var isAdmin = User.IsInRole("Admin");
            var isSuperAdmin = User.IsInRole("SuperAdmin");
            var userId = _userManager.GetUserId(User);

            var qb = await _context.QuestionBankHeaders
                .Include(q => q.Subject).ThenInclude(s => s!.Department)
                .FirstOrDefaultAsync(q => q.QuestionBankId == id);

            if (qb == null) return NotFound();

            if (isFaculty)
            {
                if (qb.CreatedById != userId)
                {
                    TempData["Error"] = "You do not own this Question Bank.";
                    return RedirectToAction(nameof(Index));
                }
            }
            else if (isAdmin && !isSuperAdmin)
            {
                var adminUser = await _userManager.GetUserAsync(User);
                if (qb.Subject?.Department?.CollegeId != adminUser?.CollegeId)
                {
                    TempData["Error"] = "You do not have permission to view this Question Bank.";
                    return RedirectToAction(nameof(Index));
                }
            }

            return RedirectToAction("Index", "Question", new { questionBankId = id });
        }

        private async Task<bool> PopulateDropdowns()
        {
            var userId = _userManager.GetUserId(User);
            var faculty = await _context.FacultyMembers.FirstOrDefaultAsync(f => f.UserId == userId);
            if (faculty == null) return false;

            ViewBag.Subjects = await _context.Subjects
                .Include(s => s.Semester)
                .Where(s => s.IsActive && s.FacultyMemberId == faculty.Id && s.DepartmentId == faculty.DepartmentId)
                .OrderBy(s => s.Name)
                .ToListAsync();

            var semesters = await _context.Semesters
                .Where(s => s.IsActive && s.SemesterNumber >= 1 && s.SemesterNumber <= 9)
                .OrderBy(s => s.SemesterNumber)
                .ToListAsync();
            ViewBag.Semesters = new SelectList(
                semesters.Select(s => new { s.Id, Name = "Sem " + s.SemesterNumber }),
                "Id", "Name");
            ViewBag.AcademicYears = await _context.AcademicYears.Where(a => a.IsActive).OrderBy(a => a.Name).ToListAsync();
            return true;
        }

        private async Task<(FacultyMember? Faculty, string? ErrorMessage)> GetActiveFacultyAndValidateAsync(int? questionBankId = null, int? subjectId = null)
        {
            var userId = _userManager.GetUserId(User);
            var faculty = await _context.FacultyMembers
                .Include(f => f.Department)
                .FirstOrDefaultAsync(f => f.UserId == userId);

            if (faculty == null || !faculty.IsActive)
            {
                return (null, "Teacher is inactive or profile does not exist.");
            }

            if (questionBankId.HasValue)
            {
                var qb = await _context.QuestionBankHeaders
                    .Include(q => q.Subject)
                    .FirstOrDefaultAsync(q => q.QuestionBankId == questionBankId.Value);

                if (qb == null)
                {
                    return (faculty, "Question Bank not found.");
                }

                if (qb.CreatedById != userId)
                {
                    return (faculty, "You do not own this Question Bank.");
                }

                if (qb.Subject == null || !qb.Subject.IsActive || qb.Subject.FacultyMemberId != faculty.Id)
                {
                    return (faculty, "The Subject of this Question Bank is not assigned to you.");
                }

                if (qb.Subject.DepartmentId != faculty.DepartmentId)
                {
                    return (faculty, "Teacher does not belong to the Subject's Faculty.");
                }
            }

            if (subjectId.HasValue)
            {
                var subject = await _context.Subjects
                    .FirstOrDefaultAsync(s => s.Id == subjectId.Value && s.IsActive);

                if (subject == null)
                {
                    return (faculty, "Subject not found.");
                }

                if (subject.FacultyMemberId != faculty.Id)
                {
                    return (faculty, "The Subject is not assigned to you.");
                }

                if (subject.DepartmentId != faculty.DepartmentId)
                {
                    return (faculty, "Teacher does not belong to the Subject's Faculty.");
                }
            }

            return (faculty, null);
        }
    }
}
