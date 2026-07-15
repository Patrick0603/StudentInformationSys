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
    public class DepartmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DepartmentController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index() =>
            View(await _context.Departments.Include(d => d.College).OrderBy(d => d.Name).ToListAsync());

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateColleges();
            return View(new Department());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Department model)
        {
            ModelState.Remove("College");
            if (!ModelState.IsValid) { await PopulateColleges(model.CollegeId); return View(model); }
            _context.Departments.Add(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Faculty created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.Departments.FindAsync(id);
            if (item == null) return NotFound();
            await PopulateColleges(item.CollegeId);
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Department model)
        {
            if (id != model.Id) return BadRequest();
            ModelState.Remove("College");
            if (!ModelState.IsValid) { await PopulateColleges(model.CollegeId); return View(model); }
            _context.Departments.Update(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Faculty updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Departments.FindAsync(id);
            if (item == null) return NotFound();

            // 1. Delete FacultyMembers (Teachers) belonging to this department
            var teachers = await _context.FacultyMembers.Where(f => f.DepartmentId == id).ToListAsync();
            foreach (var teacher in teachers)
            {
                // Delete user account if it exists
                if (!string.IsNullOrEmpty(teacher.UserId))
                {
                    var user = await _userManager.FindByIdAsync(teacher.UserId);
                    if (user != null)
                    {
                        await _userManager.DeleteAsync(user);
                    }
                }
                // Dissociate subjects assigned to teacher (just in case they are from other departments)
                var assignedSubjects = await _context.Subjects.Where(s => s.FacultyMemberId == teacher.Id).ToListAsync();
                foreach (var subject in assignedSubjects)
                {
                    subject.FacultyMemberId = null;
                }
                _context.FacultyMembers.Remove(teacher);
            }

            // 2. Delete Courses under this department
            var courses = await _context.Courses.Where(c => c.DepartmentId == id).ToListAsync();
            foreach (var course in courses)
            {
                // Delete students of this course
                var students = await _context.Students.Where(s => s.CourseId == course.Id).ToListAsync();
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

                // Delete branches of this course
                var branches = await _context.Branches.Where(b => b.CourseId == course.Id).ToListAsync();
                _context.Branches.RemoveRange(branches);

                // Delete subjects of this course
                var courseSubjects = await _context.Subjects.Where(s => s.CourseId == course.Id).ToListAsync();
                foreach (var subject in courseSubjects)
                {
                    // Delete question banks of this subject
                    var qbs = await _context.QuestionBankHeaders.Where(q => q.SubjectId == subject.Id).ToListAsync();
                    foreach (var qb in qbs)
                    {
                        // Delete questions of this question bank
                        var questions = await _context.Questions.Where(q => q.QuestionBankId == qb.QuestionBankId).ToListAsync();
                        _context.Questions.RemoveRange(questions);
                        _context.QuestionBankHeaders.Remove(qb);
                    }
                    _context.Subjects.Remove(subject);
                }

                _context.Courses.Remove(course);
            }

            // 3. Delete any remaining Subjects in this department
            var subjects = await _context.Subjects.Where(s => s.DepartmentId == id).ToListAsync();
            foreach (var subject in subjects)
            {
                // Delete question banks of this subject
                var qbs = await _context.QuestionBankHeaders.Where(q => q.SubjectId == subject.Id).ToListAsync();
                foreach (var qb in qbs)
                {
                    // Delete questions of this question bank
                    var questions = await _context.Questions.Where(q => q.QuestionBankId == qb.QuestionBankId).ToListAsync();
                    _context.Questions.RemoveRange(questions);
                    _context.QuestionBankHeaders.Remove(qb);
                }
                _context.Subjects.Remove(subject);
            }

            _context.Departments.Remove(item);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Faculty and all associated records deleted permanently.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateColleges(int selected = 0) =>
            ViewBag.Colleges = new SelectList(
                await _context.Colleges.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync(),
                "Id", "Name", selected);
    }
}
