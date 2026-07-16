using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
    public class TemplateSettingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public TemplateSettingsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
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
            var college = await _context.Colleges.FirstOrDefaultAsync();
            if (college == null)
            {
                TempData["Error"] = "No college found in the system.";
                return RedirectToAction("Index", "Home");
            }
            return RedirectToAction(nameof(Edit), new { collegeId = college.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int? collegeId)
        {
            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId.HasValue)
            {
                if (collegeId.HasValue && collegeId.Value != adminCollegeId.Value)
                {
                    return Forbid();
                }
                collegeId = adminCollegeId.Value;
            }

            if (!collegeId.HasValue)
            {
                TempData["Error"] = "College ID is required.";
                return RedirectToAction(nameof(Index));
            }

            var college = await _context.Colleges.FindAsync(collegeId.Value);
            if (college == null) return NotFound();

            var template = await _context.QuestionPaperTemplates
                .FirstOrDefaultAsync(t => t.CollegeId == collegeId.Value);

            if (template == null)
            {
                template = new QuestionPaperTemplate
                {
                    CollegeId = collegeId.Value,
                    CollegeDisplayName = college.Name,
                    LogoPosition = "Center",
                    TextAlignment = "Center",
                    HeaderFontSize = 14,
                    BodyFontSize = 11,
                    SpacingMultiplier = 1.0,
                    DividerStyle = "Solid",
                    ShowMetadataLabels = true,
                    ShowPageNumbers = true
                };
            }

            ViewBag.College = college;
            return View(template);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(QuestionPaperTemplate model, IFormFile? logoFile)
        {
            var adminCollegeId = await GetAdminCollegeId();
            if (adminCollegeId.HasValue && model.CollegeId != adminCollegeId.Value)
            {
                return Forbid();
            }

            var college = await _context.Colleges.FindAsync(model.CollegeId);
            if (college == null) return NotFound();

            if (logoFile != null)
            {
                // Validate logo type and size
                var extension = Path.GetExtension(logoFile.FileName).ToLowerInvariant();
                var allowedExtensions = new[] { ".png", ".jpg", ".jpeg", ".webp", ".gif" };
                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError("LogoPath", "Invalid image format. Allowed formats: PNG, JPG, JPEG, WEBP, GIF.");
                }

                if (logoFile.Length > 2 * 1024 * 1024) // 2 MB
                {
                    ModelState.AddModelError("LogoPath", "Logo file size must be under 2 MB.");
                }

                if (ModelState.IsValid)
                {
                    // Save logo file
                    var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "logos");
                    if (!Directory.Exists(uploadsDir))
                    {
                        Directory.CreateDirectory(uploadsDir);
                    }

                    var fileName = $"logo_c{model.CollegeId}_{DateTime.Now:yyyyMMddHHmmss}{extension}";
                    var physicalPath = Path.Combine(uploadsDir, fileName);
                    using (var stream = new FileStream(physicalPath, FileMode.Create))
                    {
                        await logoFile.CopyToAsync(stream);
                    }
                    model.LogoPath = $"/uploads/logos/{fileName}";
                }
            }
            else
            {
                // Preserve existing logo path if no new file is uploaded
                var existing = await _context.QuestionPaperTemplates
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.CollegeId == model.CollegeId);
                if (existing != null)
                {
                    model.LogoPath = existing.LogoPath;
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.College = college;
                return View(model);
            }

            var existingTemplate = await _context.QuestionPaperTemplates
                .FirstOrDefaultAsync(t => t.CollegeId == model.CollegeId);

            if (existingTemplate == null)
            {
                _context.QuestionPaperTemplates.Add(model);
            }
            else
            {
                // Update properties
                existingTemplate.CollegeDisplayName = model.CollegeDisplayName;
                existingTemplate.LogoPath = model.LogoPath;
                existingTemplate.HeaderLeftText = model.HeaderLeftText;
                existingTemplate.HeaderRightText = model.HeaderRightText;
                existingTemplate.FooterText = model.FooterText;
                existingTemplate.LogoPosition = model.LogoPosition;
                existingTemplate.LogoWidth = model.LogoWidth;
                existingTemplate.LogoHeight = model.LogoHeight;
                existingTemplate.TextAlignment = model.TextAlignment;
                existingTemplate.HeaderFontSize = model.HeaderFontSize;
                existingTemplate.BodyFontSize = model.BodyFontSize;
                existingTemplate.SpacingMultiplier = model.SpacingMultiplier;
                existingTemplate.DividerStyle = model.DividerStyle;
                existingTemplate.ShowMetadataLabels = model.ShowMetadataLabels;
                existingTemplate.ShowPageNumbers = model.ShowPageNumbers;
                existingTemplate.Instructions = model.Instructions;

                _context.QuestionPaperTemplates.Update(existingTemplate);
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Question paper template settings saved successfully.";

            // If admin, stay on Edit page, otherwise go back to Index
            if (adminCollegeId.HasValue)
            {
                return RedirectToAction(nameof(Edit), new { collegeId = model.CollegeId });
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
