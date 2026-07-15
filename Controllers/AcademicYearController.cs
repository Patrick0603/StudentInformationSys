using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
    public class AcademicYearController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AcademicYearController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index() =>
            View(await _context.AcademicYears.OrderByDescending(a => a.StartYear).ToListAsync());

        [HttpGet]
        public IActionResult Create() => View(new AcademicYear());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AcademicYear model)
        {
            if (!ModelState.IsValid) return View(model);
            if (model.IsCurrent)
            {
                // Only one current year at a time
                var existing = await _context.AcademicYears.Where(a => a.IsCurrent).ToListAsync();
                existing.ForEach(a => a.IsCurrent = false);
            }
            _context.AcademicYears.Add(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Academic Year created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.AcademicYears.FindAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AcademicYear model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);
            if (model.IsCurrent)
            {
                var others = await _context.AcademicYears.Where(a => a.IsCurrent && a.Id != id).ToListAsync();
                others.ForEach(a => a.IsCurrent = false);
            }
            _context.AcademicYears.Update(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Academic Year updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.AcademicYears.FindAsync(id);
            if (item == null) return NotFound();

            // Delete students belonging to this academic year
            var students = await _context.Students.Where(s => s.AcademicYearId == id).ToListAsync();
            foreach (var student in students)
            {
                if (!string.IsNullOrEmpty(student.UserId))
                {
                    var user = await _userManager.FindByIdAsync(student.UserId);
                    if (user != null)
                    {
                        await _userManager.DeleteAsync(user);
                    }
                }
                _context.Students.Remove(student);
            }

            // Delete question banks belonging to this academic year
            var qbs = await _context.QuestionBankHeaders.Where(q => q.AcademicYearId == id).ToListAsync();
            foreach (var qb in qbs)
            {
                var questions = await _context.Questions.Where(q => q.QuestionBankId == qb.QuestionBankId).ToListAsync();
                _context.Questions.RemoveRange(questions);
                _context.QuestionBankHeaders.Remove(qb);
            }

            _context.AcademicYears.Remove(item);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Academic Year and all associated records deleted permanently.";
            return RedirectToAction(nameof(Index));
        }
    }
}
