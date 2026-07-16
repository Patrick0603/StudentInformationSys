using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using StudentInformationSys.Services;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
    public class QuestionPaperController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly PaperGenerationService _generationService;
        private readonly QuestionSelectionService _selectionService;
        private readonly IWebHostEnvironment _env;

        public class ShuffleQuestionRequest
        {
            public int PaperId { get; set; }
            public int QuestionId { get; set; }
        }

        public QuestionPaperController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            PaperGenerationService generationService,
            QuestionSelectionService selectionService,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _generationService = generationService;
            _selectionService = selectionService;
            _env = env;
        }

        private async Task<int?> GetAdminCollegeId()
        {
            if (User.IsInRole("SuperAdmin") || User.IsInRole("GlobalAdmin")) return null;
            var user = await _userManager.GetUserAsync(User);
            return user?.CollegeId;
        }

        public async Task<IActionResult> Index()
        {
            var collegeId = await GetAdminCollegeId();
            var query = _context.GeneratedPapers
                .Include(g => g.Pattern)
                .Include(g => g.Subject)
                .Include(g => g.Semester)
                .Include(g => g.AcademicYear)
                .Include(g => g.GeneratedBy)
                .AsQueryable();

            if (collegeId.HasValue)
            {
                query = query.Where(g => g.Subject!.Department!.CollegeId == collegeId.Value);
            }

            var list = await query.OrderByDescending(g => g.GeneratedDate).ToListAsync();
            return View(list);
        }

        public async Task<IActionResult> Details(int id)
        {
            var collegeId = await GetAdminCollegeId();
            var paper = await _context.GeneratedPapers
                .Include(g => g.Pattern)
                .Include(g => g.Subject).ThenInclude(s => s.Course)
                .Include(g => g.Semester)
                .Include(g => g.AcademicYear)
                .Include(g => g.GeneratedBy)
                .Include(g => g.Questions)
                    .ThenInclude(q => q.Question)
                        .ThenInclude(qu => qu.QuestionBank)
                            .ThenInclude(qb => qb.CreatedBy)
                                .ThenInclude(u => u.College)
                .Include(g => g.Questions)
                    .ThenInclude(q => q.Question)
                        .ThenInclude(qu => qu.CreatedBy)
                            .ThenInclude(u => u.College)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (paper == null) return NotFound();

            if (collegeId.HasValue && paper.Subject?.Department?.CollegeId != collegeId.Value)
            {
                return Forbid();
            }

            return View(paper);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdownsAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int patternId, int academicYearId, string paperName, string examDateString, string? regulation, int numberOfSets = 1)
        {
            if (patternId == 0)
            {
                ModelState.AddModelError(nameof(patternId), "Please select a Paper Pattern.");
            }
            if (academicYearId == 0)
            {
                ModelState.AddModelError(nameof(academicYearId), "Please select an Academic Year.");
            }
            if (string.IsNullOrWhiteSpace(paperName))
            {
                ModelState.AddModelError(nameof(paperName), "Please enter a Paper Name.");
            }
            if (string.IsNullOrWhiteSpace(examDateString))
            {
                ModelState.AddModelError(nameof(examDateString), "Please enter an Exam Date.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var userId = _userManager.GetUserId(User);
                    GeneratedPaper? lastGeneratedPaper = null;

                    if (numberOfSets <= 1)
                    {
                        lastGeneratedPaper = await _generationService.GeneratePaperAsync(
                            patternId,
                            academicYearId,
                            paperName,
                            examDateString,
                            regulation,
                            userId ?? "");
                    }
                    else
                    {
                        for (int i = 0; i < numberOfSets; i++)
                        {
                            char setLetter = (char)('A' + i);
                            lastGeneratedPaper = await _generationService.GeneratePaperAsync(
                                patternId,
                                academicYearId,
                                paperName,
                                examDateString,
                                regulation,
                                userId ?? "",
                                setLetter.ToString());
                        }
                    }

                    TempData["Success"] = numberOfSets > 1
                        ? $"{numberOfSets} sets of Question Papers generated successfully."
                        : "Question Paper generated successfully.";

                    if (numberOfSets > 1)
                    {
                        return RedirectToAction(nameof(Index));
                    }
                    return RedirectToAction(nameof(Details), new { id = lastGeneratedPaper!.Id });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, $"Error generating question paper: {ex.Message}");
                }
            }

            await PopulateDropdownsAsync(patternId, academicYearId);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var collegeId = await GetAdminCollegeId();
            var paper = await _context.GeneratedPapers.FindAsync(id);
            if (paper == null) return NotFound();

            var subject = await _context.Subjects
                .Include(s => s.Department)
                .FirstOrDefaultAsync(s => s.Id == paper.SubjectId);

            if (collegeId.HasValue && subject?.Department?.CollegeId != collegeId.Value)
            {
                return Forbid();
            }

            if (!string.IsNullOrEmpty(paper.PDFPath))
            {
                var physicalPath = Path.Combine(_env.WebRootPath, paper.PDFPath.TrimStart('/'));
                if (System.IO.File.Exists(physicalPath))
                {
                    try
                    {
                        System.IO.File.Delete(physicalPath);
                    }
                    catch (Exception)
                    {
                        // Ignore
                    }
                }
            }

            _context.GeneratedPapers.Remove(paper);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Question paper deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdownsAsync(int? selectedPatternId = null, int? selectedYearId = null)
        {
            var collegeId = await GetAdminCollegeId();

            var patternsQuery = _context.PaperPatterns.AsQueryable();
            if (collegeId.HasValue)
            {
                patternsQuery = patternsQuery.Where(p => p.Department!.CollegeId == collegeId.Value);
            }

            ViewBag.Patterns = new SelectList(
                await patternsQuery.OrderBy(p => p.Name).ToListAsync(), 
                "Id", 
                "Name", 
                selectedPatternId);

            ViewBag.AcademicYears = new SelectList(
                await _context.AcademicYears.Where(a => a.IsActive).OrderByDescending(a => a.Name).ToListAsync(), 
                "Id", 
                "Name", 
                selectedYearId);
        }

        [HttpGet]
        public async Task<IActionResult> GetAlternativeQuestions(int paperId, int questionId)
        {
            var paper = await _context.GeneratedPapers
                .Include(p => p.Questions)
                .FirstOrDefaultAsync(p => p.Id == paperId);

            if (paper == null) return NotFound("Generated paper not found.");

            var generatedQuestion = paper.Questions.FirstOrDefault(q => q.QuestionId == questionId);
            if (generatedQuestion == null) return NotFound("Question not found in this generated paper.");

            var pattern = await _context.PaperPatterns
                .Include(p => p.Sections)
                .FirstOrDefaultAsync(p => p.Id == paper.PatternId);

            if (pattern == null) return NotFound("Associated paper pattern not found.");

            var sectionRule = pattern.Sections.FirstOrDefault(s => s.SectionName == generatedQuestion.Section);
            if (sectionRule == null) return NotFound("Section rule not found.");

            var currentQuestionIds = paper.Questions.Select(q => q.QuestionId).ToList();

            var matchingQuestions = await _selectionService.GetMatchingCandidatesAsync(
                paper.SubjectId,
                sectionRule,
                currentQuestionIds);

            var result = matchingQuestions.Select(q => new
            {
                questionId = q.QuestionId,
                questionText = q.QuestionText,
                difficulty = q.Difficulty,
                btLevel = q.BTLevel
            }).ToList();

            return Json(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ShuffleQuestion(int paperId, int questionId)
        {
            var paper = await _context.GeneratedPapers
                .Include(p => p.Questions)
                .FirstOrDefaultAsync(p => p.Id == paperId);

            if (paper == null) return NotFound("Generated paper not found.");

            var generatedQuestion = paper.Questions.FirstOrDefault(q => q.QuestionId == questionId);
            if (generatedQuestion == null) return NotFound("Question not found in this generated paper.");

            var pattern = await _context.PaperPatterns
                .Include(p => p.Sections)
                .FirstOrDefaultAsync(p => p.Id == paper.PatternId);

            if (pattern == null) return NotFound("Associated paper pattern not found.");

            var sectionRule = pattern.Sections.FirstOrDefault(s => s.SectionName == generatedQuestion.Section);
            if (sectionRule == null) return NotFound("Section rule not found.");

            var currentQuestionIds = paper.Questions.Select(q => q.QuestionId).ToList();

            var matchingQuestions = await _selectionService.GetMatchingCandidatesAsync(
                paper.SubjectId,
                sectionRule,
                currentQuestionIds);

            if (!matchingQuestions.Any())
            {
                TempData["Error"] = "No alternative questions found in the question bank matching this section's criteria.";
                return RedirectToAction(nameof(Details), new { id = paperId });
            }

            var random = new Random();
            var newQuestion = matchingQuestions[random.Next(matchingQuestions.Count)];

            _context.GeneratedPaperQuestions.Remove(generatedQuestion);
            await _context.SaveChangesAsync();

            _context.GeneratedPaperQuestions.Add(new GeneratedPaperQuestion
            {
                GeneratedPaperId = paperId,
                QuestionId = newQuestion.QuestionId,
                Section = generatedQuestion.Section,
                DisplayOrder = generatedQuestion.DisplayOrder,
                MarksPerQuestion = generatedQuestion.MarksPerQuestion
            });
            await _context.SaveChangesAsync();

            await _generationService.RegeneratePaperPdfAsync(paperId);

            TempData["Success"] = "Question shuffled successfully.";
            return RedirectToAction(nameof(Details), new { id = paperId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeQuestion(int paperId, int oldQuestionId, int newQuestionId)
        {
            var paper = await _context.GeneratedPapers
                .Include(p => p.Questions)
                .FirstOrDefaultAsync(p => p.Id == paperId);

            if (paper == null) return NotFound("Generated paper not found.");

            var generatedQuestion = paper.Questions.FirstOrDefault(q => q.QuestionId == oldQuestionId);
            if (generatedQuestion == null) return NotFound("Question not found in this generated paper.");

            var newQuestionExists = await _context.Questions.AnyAsync(q => q.QuestionId == newQuestionId);
            if (!newQuestionExists) return NotFound("The replacement question does not exist.");

            _context.GeneratedPaperQuestions.Remove(generatedQuestion);
            await _context.SaveChangesAsync();

            _context.GeneratedPaperQuestions.Add(new GeneratedPaperQuestion
            {
                GeneratedPaperId = paperId,
                QuestionId = newQuestionId,
                Section = generatedQuestion.Section,
                DisplayOrder = generatedQuestion.DisplayOrder,
                MarksPerQuestion = generatedQuestion.MarksPerQuestion
            });
            await _context.SaveChangesAsync();

            await _generationService.RegeneratePaperPdfAsync(paperId);

            TempData["Success"] = "Question replaced successfully.";
            return RedirectToAction(nameof(Details), new { id = paperId });
        }
    }
}
