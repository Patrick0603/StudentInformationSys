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
    public class CourseController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CourseController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index() =>
            View(await _context.Courses
                .Include(c => c.Department).ThenInclude(d => d!.College)
                .OrderBy(c => c.Name)
                .ToListAsync());

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDepartments();
            return View(new Course());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course model)
        {
            ModelState.Remove("Department");
            if (!ModelState.IsValid) { await PopulateDepartments(model.DepartmentId); return View(model); }
            _context.Courses.Add(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Course created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.Courses.FindAsync(id);
            if (item == null) return NotFound();
            await PopulateDepartments(item.DepartmentId);
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Course model)
        {
            if (id != model.Id) return BadRequest();
            ModelState.Remove("Department");
            if (!ModelState.IsValid) { await PopulateDepartments(model.DepartmentId); return View(model); }
            _context.Courses.Update(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Course updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Courses.FindAsync(id);
            if (item == null) return NotFound();

            // Delete students
            var students = await _context.Students.Where(s => s.CourseId == id).ToListAsync();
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

            // Delete branches
            var branches = await _context.Branches.Where(b => b.CourseId == id).ToListAsync();
            _context.Branches.RemoveRange(branches);

            // Delete subjects
            var subjects = await _context.Subjects.Where(s => s.CourseId == id).ToListAsync();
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

            _context.Courses.Remove(item);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Course and all associated records deleted permanently.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDepartments(int selected = 0)
        {
            var departments = await _context.Departments
                .Where(d => d.IsActive)
                .Include(d => d.College)
                .OrderBy(d => d.College!.Name)
                .ThenBy(d => d.Name)
                .ToListAsync();

            var selectListItems = departments.Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = $"{d.College!.Name} - {d.Name}",
                Selected = d.Id == selected
            }).ToList();

            ViewBag.Departments = selectListItems;
        }
    }
}
