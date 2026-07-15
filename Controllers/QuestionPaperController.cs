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
        private readonly IWebHostEnvironment _env;

        public QuestionPaperController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            PaperGenerationService generationService,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _generationService = generationService;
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
        public async Task<IActionResult> Create(int patternId, int academicYearId, string paperName, string examDateString, string? regulation)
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
                    var generatedPaper = await _generationService.GeneratePaperAsync(
                        patternId,
                        academicYearId,
                        paperName,
                        examDateString,
                        regulation,
                        userId ?? "");

                    TempData["Success"] = "Question Paper generated successfully.";
                    return RedirectToAction(nameof(Details), new { id = generatedPaper.Id });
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
    }
}
