using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
    public class SemesterController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public SemesterController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index() =>
            View(await _context.Semesters.Where(s => s.SemesterNumber <= 9).OrderBy(s => s.SemesterNumber).ToListAsync());

        [HttpGet]
        public IActionResult Create() => View(new Semester());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Semester model)
        {
            if (!ModelState.IsValid) return View(model);
            if (model.SemesterNumber < 1 || model.SemesterNumber > 9)
            {
                ModelState.AddModelError(nameof(model.SemesterNumber), "Semester number must be between 1 and 9.");
                return View(model);
            }
            _context.Semesters.Add(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Semester created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.Semesters.FindAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Semester model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);
            if (model.SemesterNumber < 1 || model.SemesterNumber > 9)
            {
                ModelState.AddModelError(nameof(model.SemesterNumber), "Semester number must be between 1 and 9.");
                return View(model);
            }
            _context.Semesters.Update(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Semester updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Semesters.FindAsync(id);
            if (item == null) return NotFound();

            // Delete students belonging to this semester
            var students = await _context.Students.Where(s => s.SemesterId == id).ToListAsync();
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

            // Delete subjects belonging to this semester
            var subjects = await _context.Subjects.Where(s => s.SemesterId == id).ToListAsync();
            foreach (var subject in subjects)
            {
                var qbs = await _context.QuestionBankHeaders.Where(q => q.SubjectId == subject.Id).ToListAsync();
                foreach (var qb in qbs)
                {
                    var questions = await _context.Questions.Where(q => q.QuestionBankId == qb.QuestionBankId).ToListAsync();
                    _context.Questions.RemoveRange(questions);
                    _context.QuestionBankHeaders.Remove(qb);
                }
                _context.Subjects.Remove(subject);
            }

            // Delete question banks belonging to this semester
            var questionBanks = await _context.QuestionBankHeaders.Where(q => q.SemesterId == id).ToListAsync();
            foreach (var qb in questionBanks)
            {
                var questions = await _context.Questions.Where(q => q.QuestionBankId == qb.QuestionBankId).ToListAsync();
                _context.Questions.RemoveRange(questions);
                _context.QuestionBankHeaders.Remove(qb);
            }

            _context.Semesters.Remove(item);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Semester and all associated records deleted permanently.";
            return RedirectToAction(nameof(Index));
        }
    }
}
