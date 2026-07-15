using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
    public class GenderController : Controller
    {
        private readonly ApplicationDbContext _context;
        public GenderController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index() =>
            View(await _context.Genders.OrderBy(g => g.Name).ToListAsync());

        [HttpGet]
        public IActionResult Create() => View(new Gender());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Gender model)
        {
            if (!ModelState.IsValid) return View(model);
            _context.Genders.Add(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Gender created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var gender = await _context.Genders.FindAsync(id);
            if (gender == null) return NotFound();
            return View(gender);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Gender model)
        {
            if (id != model.Id) return BadRequest();
            if (!ModelState.IsValid) return View(model);
            _context.Genders.Update(model);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Gender updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var gender = await _context.Genders.FindAsync(id);
            if (gender == null) return NotFound();
            gender.IsActive = false;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Gender deactivated.";
            return RedirectToAction(nameof(Index));
        }
    }
}
