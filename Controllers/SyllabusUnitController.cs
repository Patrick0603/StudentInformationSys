using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin,Faculty")]
    public class SyllabusUnitController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SyllabusUnitController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<bool> HasAccessToSubjectAsync(int subjectId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return false;

            var subject = await _context.Subjects
                .Include(s => s.Department)
                .Include(s => s.FacultyMember)
                .FirstOrDefaultAsync(s => s.Id == subjectId);

            if (subject == null) return false;

            if (User.IsInRole("SuperAdmin") || User.IsInRole("GlobalAdmin"))
            {
                return true;
            }

            if (User.IsInRole("Admin"))
            {
                return subject.Department?.CollegeId == user.CollegeId;
            }

            if (User.IsInRole("Faculty"))
            {
                return subject.FacultyMember?.UserId == user.Id;
            }

            return false;
        }

        public async Task<IActionResult> Index(int subjectId)
        {
            if (!await HasAccessToSubjectAsync(subjectId))
            {
                TempData["Error"] = "You do not have permission to access syllabus units for this subject.";
                return RedirectToAction("Index", "Home");
            }

            var subject = await _context.Subjects
                .Include(s => s.Course)
                .Include(s => s.Semester)
                .FirstOrDefaultAsync(s => s.Id == subjectId);

            if (subject == null) return NotFound();

            var units = await _context.SyllabusUnits
                .Where(u => u.SubjectId == subjectId)
                .OrderBy(u => u.UnitNumber)
                .ToListAsync();

            ViewBag.Subject = subject;
            return View(units);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int subjectId, int unitNumber, string title)
        {
            if (!await HasAccessToSubjectAsync(subjectId))
            {
                return Forbid();
            }

            if (unitNumber <= 0)
            {
                TempData["Error"] = "Unit Number must be positive.";
                return RedirectToAction(nameof(Index), new { subjectId });
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["Error"] = "Unit Title is required.";
                return RedirectToAction(nameof(Index), new { subjectId });
            }

            title = title.Trim();

            // Check uniqueness constraints
            var numberExists = await _context.SyllabusUnits
                .AnyAsync(u => u.SubjectId == subjectId && u.UnitNumber == unitNumber);
            if (numberExists)
            {
                TempData["Error"] = $"Unit Number {unitNumber} already exists for this subject.";
                return RedirectToAction(nameof(Index), new { subjectId });
            }

            var titleExists = await _context.SyllabusUnits
                .AnyAsync(u => u.SubjectId == subjectId && u.Title.ToLower() == title.ToLower());
            if (titleExists)
            {
                TempData["Error"] = $"A unit with title '{title}' already exists for this subject.";
                return RedirectToAction(nameof(Index), new { subjectId });
            }

            var unit = new SyllabusUnit
            {
                SubjectId = subjectId,
                UnitNumber = unitNumber,
                Title = title,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.SyllabusUnits.Add(unit);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Syllabus unit created successfully.";
            return RedirectToAction(nameof(Index), new { subjectId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, int unitNumber, string title)
        {
            var unit = await _context.SyllabusUnits.FindAsync(id);
            if (unit == null) return NotFound();

            var subjectId = unit.SubjectId;
            if (!await HasAccessToSubjectAsync(subjectId))
            {
                return Forbid();
            }

            if (unitNumber <= 0)
            {
                TempData["Error"] = "Unit Number must be positive.";
                return RedirectToAction(nameof(Index), new { subjectId });
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["Error"] = "Unit Title is required.";
                return RedirectToAction(nameof(Index), new { subjectId });
            }

            title = title.Trim();

            // Check uniqueness constraints excluding this unit
            var numberExists = await _context.SyllabusUnits
                .AnyAsync(u => u.SubjectId == subjectId && u.UnitNumber == unitNumber && u.Id != id);
            if (numberExists)
            {
                TempData["Error"] = $"Another unit with number {unitNumber} already exists.";
                return RedirectToAction(nameof(Index), new { subjectId });
            }

            var titleExists = await _context.SyllabusUnits
                .AnyAsync(u => u.SubjectId == subjectId && u.Title.ToLower() == title.ToLower() && u.Id != id);
            if (titleExists)
            {
                TempData["Error"] = $"Another unit with title '{title}' already exists.";
                return RedirectToAction(nameof(Index), new { subjectId });
            }

            unit.UnitNumber = unitNumber;
            unit.Title = title;
            unit.ModifiedAt = DateTime.UtcNow;

            _context.SyllabusUnits.Update(unit);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Syllabus unit updated successfully.";
            return RedirectToAction(nameof(Index), new { subjectId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var unit = await _context.SyllabusUnits.FindAsync(id);
            if (unit == null) return NotFound();

            var subjectId = unit.SubjectId;
            if (!await HasAccessToSubjectAsync(subjectId))
            {
                return Forbid();
            }

            unit.IsActive = !unit.IsActive;
            unit.ModifiedAt = DateTime.UtcNow;

            _context.SyllabusUnits.Update(unit);
            await _context.SaveChangesAsync();

            TempData["Success"] = unit.IsActive ? "Syllabus unit restored successfully." : "Syllabus unit archived successfully.";
            return RedirectToAction(nameof(Index), new { subjectId });
        }

        [HttpGet]
        public async Task<IActionResult> UnassignedQuestionsReview(int subjectId)
        {
            if (!await HasAccessToSubjectAsync(subjectId))
            {
                TempData["Error"] = "You do not have permission to view unassigned questions for this subject.";
                return RedirectToAction("Index", "Home");
            }

            var subject = await _context.Subjects
                .Include(s => s.Course)
                .Include(s => s.Semester)
                .FirstOrDefaultAsync(s => s.Id == subjectId);

            if (subject == null) return NotFound();

            var questions = await _context.Questions
                .Include(q => q.QuestionBank)
                .Where(q => q.SyllabusUnitId == null && q.Unit != null && q.Unit.Trim() != "" && q.QuestionBank!.SubjectId == subjectId)
                .ToListAsync();

            var activeUnits = await _context.SyllabusUnits
                .Where(u => u.SubjectId == subjectId && u.IsActive)
                .OrderBy(u => u.UnitNumber)
                .ToListAsync();

            ViewBag.Subject = subject;
            ViewBag.ActiveUnits = new SelectList(
                activeUnits.Select(u => new { u.Id, Text = $"Unit {u.UnitNumber} - {u.Title}" }),
                "Id", "Text");

            return View(questions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MapLegacyQuestion(int questionId, int syllabusUnitId)
        {
            var question = await _context.Questions
                .Include(q => q.QuestionBank)
                .FirstOrDefaultAsync(q => q.QuestionId == questionId);

            if (question == null) return NotFound();

            var subjectId = question.QuestionBank!.SubjectId;
            if (!await HasAccessToSubjectAsync(subjectId))
            {
                return Forbid();
            }

            var unit = await _context.SyllabusUnits.FindAsync(syllabusUnitId);
            if (unit == null || unit.SubjectId != subjectId || !unit.IsActive)
            {
                TempData["Error"] = "Selected unit is invalid or inactive.";
                return RedirectToAction(nameof(UnassignedQuestionsReview), new { subjectId });
            }

            question.SyllabusUnitId = syllabusUnitId;
            question.ModifiedDate = DateTime.Now;

            _context.Questions.Update(question);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Legacy question successfully mapped to the syllabus unit.";
            return RedirectToAction(nameof(UnassignedQuestionsReview), new { subjectId });
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetActiveUnitsByQuestionBank(int questionBankId)
        {
            var qb = await _context.QuestionBankHeaders.FirstOrDefaultAsync(q => q.QuestionBankId == questionBankId);
            if (qb == null) return Json(new List<object>());

            var units = await _context.SyllabusUnits
                .Where(u => u.SubjectId == qb.SubjectId && u.IsActive)
                .OrderBy(u => u.UnitNumber)
                .Select(u => new { id = u.Id, text = $"Unit {u.UnitNumber} - {u.Title}" })
                .ToListAsync();

            return Json(units);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetActiveUnitsBySubject(int subjectId)
        {
            var units = await _context.SyllabusUnits
                .Where(u => u.SubjectId == subjectId && u.IsActive)
                .OrderBy(u => u.UnitNumber)
                .Select(u => new { id = u.Id, text = $"Unit {u.UnitNumber} - {u.Title}" })
                .ToListAsync();

            return Json(units);
        }

        [HttpGet]
        public async Task<IActionResult> SubjectsList()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var subjectsQuery = _context.Subjects
                .Include(s => s.Course)
                .Include(s => s.Semester)
                .Include(s => s.Department)
                .Include(s => s.FacultyMember)
                .Where(s => s.IsActive);

            if (User.IsInRole("Admin") && !User.IsInRole("SuperAdmin") && !User.IsInRole("GlobalAdmin"))
            {
                subjectsQuery = subjectsQuery.Where(s => s.Department!.CollegeId == user.CollegeId);
            }
            else if (User.IsInRole("Faculty"))
            {
                subjectsQuery = subjectsQuery.Where(s => s.FacultyMember!.UserId == user.Id);
            }

            var subjects = await subjectsQuery.ToListAsync();

            var model = new List<SubjectSyllabusViewModel>();

            foreach (var sub in subjects)
            {
                var unitsCount = await _context.SyllabusUnits
                    .CountAsync(u => u.SubjectId == sub.Id && u.IsActive);

                var unmappedCount = await _context.Questions
                    .CountAsync(q => q.SyllabusUnitId == null && q.Unit != null && q.Unit.Trim() != "" && q.QuestionBank!.SubjectId == sub.Id);

                model.Add(new SubjectSyllabusViewModel
                {
                    SubjectId = sub.Id,
                    SubjectName = sub.Name,
                    SubjectCode = sub.Code ?? "—",
                    CourseName = sub.Course?.Name ?? "—",
                    SemesterName = sub.Semester?.Name ?? "—",
                    SyllabusUnitsCount = unitsCount,
                    UnmappedQuestionsCount = unmappedCount,
                    FacultyName = sub.FacultyMember?.FullName ?? "—"
                });
            }

            return View(model);
        }
    }

    public class SubjectSyllabusViewModel
    {
        public int SubjectId { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public string SubjectCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public string SemesterName { get; set; } = string.Empty;
        public int SyllabusUnitsCount { get; set; }
        public int UnmappedQuestionsCount { get; set; }
        public string FacultyName { get; set; } = string.Empty;
    }
}
