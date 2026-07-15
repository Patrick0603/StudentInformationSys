using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
    public class CollegeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CollegeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index() =>
            View(await _context.Colleges.OrderBy(c => c.Name).ToListAsync());

        [HttpGet]
        public IActionResult Create() => View(new College());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(College model)
        {
            if (!ModelState.IsValid) return View(model);
            _context.Colleges.Add(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "College created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var item = await _context.Colleges.FindAsync(id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, College model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);
            _context.Colleges.Update(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "College updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var item = await _context.Colleges
                .Include(c => c.Departments)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (item == null) return NotFound();
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.Colleges.FindAsync(id);
            if (item == null) return NotFound();

            // Find all departments/faculties in this college
            var depts = await _context.Departments.Where(d => d.CollegeId == id).ToListAsync();
            foreach (var dept in depts)
            {
                // 1. Delete FacultyMembers (Teachers) belonging to this department
                var teachers = await _context.FacultyMembers.Where(f => f.DepartmentId == dept.Id).ToListAsync();
                foreach (var teacher in teachers)
                {
                    if (!string.IsNullOrEmpty(teacher.UserId))
                    {
                        var user = await _userManager.FindByIdAsync(teacher.UserId);
                        if (user != null)
                        {
                            await _userManager.DeleteAsync(user);
                        }
                    }
                    var assignedSubjects = await _context.Subjects.Where(s => s.FacultyMemberId == teacher.Id).ToListAsync();
                    foreach (var subject in assignedSubjects)
                    {
                        subject.FacultyMemberId = null;
                    }
                    _context.FacultyMembers.Remove(teacher);
                }

                // 2. Delete Courses under this department
                var courses = await _context.Courses.Where(c => c.DepartmentId == dept.Id).ToListAsync();
                foreach (var course in courses)
                {
                    // Delete students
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

                    // Delete branches
                    var branches = await _context.Branches.Where(b => b.CourseId == course.Id).ToListAsync();
                    _context.Branches.RemoveRange(branches);

                    // Delete subjects
                    var courseSubjects = await _context.Subjects.Where(s => s.CourseId == course.Id).ToListAsync();
                    foreach (var subject in courseSubjects)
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

                    _context.Courses.Remove(course);
                }

                // 3. Delete any remaining Subjects in this department
                var subjects = await _context.Subjects.Where(s => s.DepartmentId == dept.Id).ToListAsync();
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

                _context.Departments.Remove(dept);
            }

            _context.Colleges.Remove(item);
            await _context.SaveChangesAsync();
            TempData["Success"] = "College and all associated records deleted permanently.";
            return RedirectToAction(nameof(Index));
        }
    }
}
