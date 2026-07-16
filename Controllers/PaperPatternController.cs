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
    [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
    public class PaperPatternController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public PaperPatternController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<int?> GetAdminCollegeId()
        {
            if (User.IsInRole("SuperAdmin")) return null;
            var user = await _userManager.GetUserAsync(User);
            return user?.CollegeId;
        }

        public async Task<IActionResult> Index()
        {
            var collegeId = await GetAdminCollegeId();
            var query = _context.PaperPatterns
                .Include(p => p.Department)
                .Include(p => p.Course)
                .Include(p => p.Subject)
                .Include(p => p.Semester)
                .Include(p => p.CreatedBy)
                .AsQueryable();

            if (collegeId.HasValue)
            {
                query = query.Where(p => p.Department!.CollegeId == collegeId.Value);
            }

            var list = await query.OrderByDescending(p => p.CreatedDate).ToListAsync();
            return View(list);
        }

        public async Task<IActionResult> Details(int id)
        {
            var collegeId = await GetAdminCollegeId();
            var pattern = await _context.PaperPatterns
                .Include(p => p.Department)
                .Include(p => p.Course)
                .Include(p => p.Subject)
                .Include(p => p.Semester)
                .Include(p => p.CreatedBy)
                .Include(p => p.Sections)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pattern == null) return NotFound();

            if (collegeId.HasValue && pattern.Department?.CollegeId != collegeId.Value)
            {
                return Forbid();
            }

            return View(pattern);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdownsAsync();
            return View(new PaperPattern());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PaperPattern pattern)
        {
            int calculatedTotal = 0;
            if (pattern.Sections != null)
            {
                foreach (var s in pattern.Sections)
                {
                    if (s.AttemptQuestions > s.QuestionCount)
                    {
                        ModelState.AddModelError(string.Empty, $"In {s.SectionName}, Attempt Questions ({s.AttemptQuestions}) cannot be greater than Total Questions ({s.QuestionCount}).");
                    }
                }
                calculatedTotal = pattern.Sections.Sum(s => s.AttemptQuestions * s.MarksPerQuestion);
            }

            if (calculatedTotal != pattern.TotalMarks)
            {
                ModelState.AddModelError(string.Empty, $"Total Marks ({pattern.TotalMarks}) does not match the sum of sections ({calculatedTotal}). Please verify.");
            }

            if (ModelState.IsValid)
            {
                var userId = _userManager.GetUserId(User);
                pattern.CreatedById = userId;
                pattern.CreatedDate = DateTime.Now;
                pattern.IsActive = true;

                _context.PaperPatterns.Add(pattern);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Paper pattern created successfully.";
                return RedirectToAction(nameof(Index));
            }

            await PopulateDropdownsAsync(pattern);
            return View(pattern);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var collegeId = await GetAdminCollegeId();
            var pattern = await _context.PaperPatterns
                .Include(p => p.Sections)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pattern == null) return NotFound();

            if (collegeId.HasValue)
            {
                var dep = await _context.Departments.FindAsync(pattern.DepartmentId);
                if (dep != null && dep.CollegeId != collegeId.Value)
                {
                    return Forbid();
                }
            }

            await PopulateDropdownsAsync(pattern);
            return View(pattern);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PaperPattern pattern)
        {
            if (id != pattern.Id) return NotFound();

            int calculatedTotal = 0;
            if (pattern.Sections != null)
            {
                foreach (var s in pattern.Sections)
                {
                    if (s.AttemptQuestions > s.QuestionCount)
                    {
                        ModelState.AddModelError(string.Empty, $"In {s.SectionName}, Attempt Questions ({s.AttemptQuestions}) cannot be greater than Total Questions ({s.QuestionCount}).");
                    }
                }
                calculatedTotal = pattern.Sections.Sum(s => s.AttemptQuestions * s.MarksPerQuestion);
            }

            if (calculatedTotal != pattern.TotalMarks)
            {
                ModelState.AddModelError(string.Empty, $"Total Marks ({pattern.TotalMarks}) does not match the sum of sections ({calculatedTotal}).");
            }

            if (ModelState.IsValid)
            {
                var existingPattern = await _context.PaperPatterns
                    .Include(p => p.Sections)
                    .FirstOrDefaultAsync(p => p.Id == id);

                if (existingPattern == null) return NotFound();

                existingPattern.Name = pattern.Name;
                existingPattern.DepartmentId = pattern.DepartmentId;
                existingPattern.CourseId = pattern.CourseId;
                existingPattern.SubjectId = pattern.SubjectId;
                existingPattern.SemesterId = pattern.SemesterId;
                existingPattern.ExamType = pattern.ExamType;
                existingPattern.TotalMarks = pattern.TotalMarks;
                existingPattern.DurationMinutes = pattern.DurationMinutes;
                existingPattern.ClassYear = pattern.ClassYear;
                existingPattern.Regulation = pattern.Regulation;

                _context.PaperPatternSections.RemoveRange(existingPattern.Sections);

                foreach (var s in pattern.Sections ?? new List<PaperPatternSection>())
                {
                    existingPattern.Sections.Add(new PaperPatternSection
                    {
                        SectionName = s.SectionName,
                        QuestionCount = s.QuestionCount,
                        AttemptQuestions = s.AttemptQuestions,
                        MarksPerQuestion = s.MarksPerQuestion,
                        QuestionType = s.QuestionType,
                        BTLevelDistribution = s.BTLevelDistribution,
                        DifficultyDistribution = s.DifficultyDistribution,
                        SyllabusUnitIds = s.SyllabusUnitIds
                    });
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = "Paper pattern updated successfully.";
                return RedirectToAction(nameof(Index));
            }

            await PopulateDropdownsAsync(pattern);
            return View(pattern);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var collegeId = await GetAdminCollegeId();
            var pattern = await _context.PaperPatterns.FindAsync(id);
            if (pattern == null) return NotFound();

            if (collegeId.HasValue)
            {
                var dep = await _context.Departments.FindAsync(pattern.DepartmentId);
                if (dep != null && dep.CollegeId != collegeId.Value)
                {
                    return Forbid();
                }
            }

            _context.PaperPatterns.Remove(pattern);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Paper pattern deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdownsAsync(PaperPattern? pattern = null)
        {
            var collegeId = await GetAdminCollegeId();

            var departmentsQuery = _context.Departments.AsQueryable();
            var coursesQuery = _context.Courses.AsQueryable();
            var subjectsQuery = _context.Subjects.AsQueryable();

            if (collegeId.HasValue)
            {
                departmentsQuery = departmentsQuery.Where(d => d.CollegeId == collegeId.Value);
                coursesQuery = coursesQuery.Where(c => c.Department!.CollegeId == collegeId.Value);
                subjectsQuery = subjectsQuery.Where(s => s.Department!.CollegeId == collegeId.Value);
            }

            var courseList = await coursesQuery
                .Select(c => new { c.Id, c.Name, c.DepartmentId })
                .OrderBy(c => c.Name)
                .ToListAsync();

            var subjectList = await subjectsQuery
                .Select(s => new { s.Id, s.Name, s.CourseId, s.SemesterId })
                .OrderBy(s => s.Name)
                .ToListAsync();

            var semesterList = await _context.Semesters
                .Select(s => new { s.Id, s.Name, s.SemesterNumber })
                .OrderBy(s => s.SemesterNumber)
                .ToListAsync();

            ViewBag.CoursesJson = System.Text.Json.JsonSerializer.Serialize(courseList);
            ViewBag.SubjectsJson = System.Text.Json.JsonSerializer.Serialize(subjectList);
            ViewBag.SemestersJson = System.Text.Json.JsonSerializer.Serialize(semesterList);

            ViewBag.Departments = new SelectList(await departmentsQuery.OrderBy(d => d.Name).ToListAsync(), "Id", "Name", pattern?.DepartmentId);
            ViewBag.Courses = new SelectList(await coursesQuery.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", pattern?.CourseId);
            ViewBag.Subjects = new SelectList(await subjectsQuery.OrderBy(s => s.Name).ToListAsync(), "Id", "Name", pattern?.SubjectId);
            ViewBag.Semesters = new SelectList(await _context.Semesters.OrderBy(s => s.SemesterNumber).ToListAsync(), "Id", "Name", pattern?.SemesterId);
            ViewBag.ExamTypes = new[] { "Mid-Term", "End-Semester", "Unit-Test", "Mock-Exam" };
        }
    }
}
