using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using StudentInformationSys.Models.ViewModels;
using StudentInformationSys.Services;

namespace StudentInformationSys.Controllers
{
    [Authorize(Roles = "Faculty")]
    public class QuestionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public QuestionController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index(int questionBankId, string? difficulty, string? btLevel, string? searchTerm, int? syllabusUnitId)
        {
            var isFaculty = User.IsInRole("Faculty");
            var isAdmin = User.IsInRole("Admin");
            var isSuperAdmin = User.IsInRole("SuperAdmin");
            var userId = _userManager.GetUserId(User);

            var qb = await _context.QuestionBankHeaders
                .Include(q => q.Subject).ThenInclude(s => s!.Department)
                .Include(q => q.Semester)
                .Include(q => q.AcademicYear)
                .FirstOrDefaultAsync(q => q.QuestionBankId == questionBankId);

            if (qb == null) return NotFound();

            if (isFaculty)
            {
                if (qb.CreatedById != userId)
                {
                    TempData["Error"] = "You do not own this Question Bank.";
                    return RedirectToAction("Index", "QuestionBankHeader");
                }
            }
            else if (isAdmin && !isSuperAdmin)
            {
                var adminUser = await _userManager.GetUserAsync(User);
                if (qb.Subject?.Department?.CollegeId != adminUser?.CollegeId)
                {
                    TempData["Error"] = "You do not have permission to view this Question Bank.";
                    return RedirectToAction("Index", "QuestionBankHeader");
                }
            }
            // SuperAdmin has no restrictions

            var questions = _context.Questions
                .Include(q => q.QuestionBank)
                .Include(q => q.CreatedBy)
                .Include(q => q.SyllabusUnit)
                .Where(q => q.QuestionBankId == questionBankId)
                .AsQueryable();

            if (!string.IsNullOrEmpty(difficulty))
            {
                questions = questions.Where(q => q.Difficulty == difficulty);
            }

            if (!string.IsNullOrEmpty(btLevel))
            {
                questions = questions.Where(q => q.BTLevel == btLevel);
            }

            if (syllabusUnitId.HasValue && syllabusUnitId.Value > 0)
            {
                questions = questions.Where(q => q.SyllabusUnitId == syllabusUnitId.Value);
            }

            if (!string.IsNullOrEmpty(searchTerm))
            {
                questions = questions.Where(q => q.QuestionText.Contains(searchTerm));
            }

            var model = await questions
                .OrderBy(q => q.SyllabusUnit == null ? 99999 : q.SyllabusUnit.UnitNumber)
                .ThenByDescending(q => q.CreatedDate)
                .ToListAsync();

            var unitsList = await _context.SyllabusUnits
                .Where(u => u.SubjectId == qb.SubjectId)
                .OrderBy(u => u.UnitNumber)
                .Select(u => new { u.Id, Text = $"Unit {u.UnitNumber} - {u.Title}" })
                .ToListAsync();

            ViewBag.QuestionBank = qb;
            ViewBag.Difficulties = new SelectList(new[] { "Easy", "Medium", "Hard" }, difficulty);
            ViewBag.BTLevels = new SelectList(new[] { "BT1", "BT2", "BT3", "BT4", "BT5", "BT6" }, btLevel);
            ViewBag.SyllabusUnits = new SelectList(unitsList, "Id", "Text", syllabusUnitId);
            ViewBag.SearchTerm = searchTerm;
            ViewBag.SyllabusUnitId = syllabusUnitId;

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int questionBankId)
        {
            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: questionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "QuestionBankHeader");
            }

            await PopulateSyllabusUnitsAsync(questionBankId);
            return View(new QuestionVM { QuestionBankId = questionBankId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(QuestionVM model)
        {
            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: model.QuestionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "QuestionBankHeader");
            }

            var qb = await _context.QuestionBankHeaders.FirstOrDefaultAsync(q => q.QuestionBankId == model.QuestionBankId);
            if (qb != null)
            {
                var hasActiveUnits = await _context.SyllabusUnits.AnyAsync(u => u.SubjectId == qb.SubjectId && u.IsActive);
                if (hasActiveUnits)
                {
                    if (!model.SyllabusUnitId.HasValue || model.SyllabusUnitId == 0)
                    {
                        ModelState.AddModelError(nameof(model.SyllabusUnitId), "Please select a Syllabus Unit.");
                    }
                    else
                    {
                        var isValid = await _context.SyllabusUnits
                            .AnyAsync(u => u.Id == model.SyllabusUnitId.Value && u.SubjectId == qb.SubjectId && u.IsActive);
                        if (!isValid)
                        {
                            ModelState.AddModelError(nameof(model.SyllabusUnitId), "Selected unit is invalid.");
                        }
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateSyllabusUnitsAsync(model.QuestionBankId, model.SyllabusUnitId);
                return View(model);
            }

            var diagramPath = await SaveDiagramFileAsync(model.DiagramFile);

            var question = new Question
            {
                QuestionBankId = model.QuestionBankId,
                QuestionType = model.QuestionType,
                SyllabusUnitId = model.SyllabusUnitId,
                BTLevel = model.BTLevel,
                Difficulty = model.Difficulty,
                QuestionText = model.QuestionText,
                Option1 = model.Option1,
                Option2 = model.Option2,
                Option3 = model.Option3,
                Option4 = model.Option4,
                CorrectOption = model.CorrectOption,
                DiagramPath = diagramPath,
                CreatedById = _userManager.GetUserId(User),
                CreatedDate = DateTime.Now,
                ModifiedDate = DateTime.Now,
                IsActive = true
            };

            _context.Questions.Add(question);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Question created successfully.";
            return RedirectToAction("Index", new { questionBankId = model.QuestionBankId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var question = await _context.Questions.FindAsync(id);
            if (question == null) return NotFound();

            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: question.QuestionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "QuestionBankHeader");
            }

            await PopulateSyllabusUnitsAsync(question.QuestionBankId, question.SyllabusUnitId);
            return View(new QuestionVM
            {
                QuestionId = question.QuestionId,
                QuestionBankId = question.QuestionBankId,
                QuestionType = question.QuestionType,
                Unit = question.Unit,
                SyllabusUnitId = question.SyllabusUnitId,
                BTLevel = question.BTLevel,
                Difficulty = question.Difficulty,
                QuestionText = question.QuestionText,
                Option1 = question.Option1,
                Option2 = question.Option2,
                Option3 = question.Option3,
                Option4 = question.Option4,
                CorrectOption = question.CorrectOption,
                DiagramPath = question.DiagramPath
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, QuestionVM model)
        {
            if (id != model.QuestionId) return BadRequest();

            var question = await _context.Questions.FindAsync(id);
            if (question == null) return NotFound();

            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: question.QuestionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "QuestionBankHeader");
            }

            var qb = await _context.QuestionBankHeaders.FirstOrDefaultAsync(q => q.QuestionBankId == question.QuestionBankId);
            if (qb != null)
            {
                var hasActiveUnits = await _context.SyllabusUnits.AnyAsync(u => u.SubjectId == qb.SubjectId && u.IsActive);
                if (hasActiveUnits)
                {
                    if (!model.SyllabusUnitId.HasValue || model.SyllabusUnitId == 0)
                    {
                        ModelState.AddModelError(nameof(model.SyllabusUnitId), "Please select a Syllabus Unit.");
                    }
                    else
                    {
                        var isValid = await _context.SyllabusUnits
                            .AnyAsync(u => u.Id == model.SyllabusUnitId.Value && u.SubjectId == qb.SubjectId && u.IsActive);
                        if (!isValid)
                        {
                            ModelState.AddModelError(nameof(model.SyllabusUnitId), "Selected unit is invalid.");
                        }
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateSyllabusUnitsAsync(question.QuestionBankId, model.SyllabusUnitId);
                return View(model);
            }

            if (model.RemoveDiagram)
            {
                if (!string.IsNullOrEmpty(question.DiagramPath))
                {
                    var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", question.DiagramPath.TrimStart('/'));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        try { System.IO.File.Delete(oldFilePath); } catch {}
                    }
                }
                question.DiagramPath = null;
            }
            else if (model.DiagramFile != null)
            {
                if (!string.IsNullOrEmpty(question.DiagramPath))
                {
                    var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", question.DiagramPath.TrimStart('/'));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        try { System.IO.File.Delete(oldFilePath); } catch {}
                    }
                }
                var newPath = await SaveDiagramFileAsync(model.DiagramFile);
                question.DiagramPath = newPath;
            }

            question.QuestionType = model.QuestionType;
            question.SyllabusUnitId = model.SyllabusUnitId;
            question.BTLevel = model.BTLevel;
            question.Difficulty = model.Difficulty;
            question.QuestionText = model.QuestionText;
            question.Option1 = model.Option1;
            question.Option2 = model.Option2;
            question.Option3 = model.Option3;
            question.Option4 = model.Option4;
            question.CorrectOption = model.CorrectOption;
            question.ModifiedDate = DateTime.Now;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Question updated successfully.";
            return RedirectToAction("Index", new { questionBankId = question.QuestionBankId });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var question = await _context.Questions.FindAsync(id);
            if (question == null) return NotFound();

            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: question.QuestionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "QuestionBankHeader");
            }

            return View(question);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var question = await _context.Questions.FindAsync(id);
            if (question == null) return NotFound();

            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: question.QuestionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "QuestionBankHeader");
            }

            var questionBankId = question.QuestionBankId;
            _context.Questions.Remove(question);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Question deleted successfully.";
            return RedirectToAction("Index", new { questionBankId });
        }

        [HttpGet]
        public async Task<IActionResult> BulkCreate(int questionBankId)
        {
            if (!User.IsInRole("Faculty")) return Forbid();

            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: questionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "QuestionBankHeader");
            }

            var qb = await _context.QuestionBankHeaders
                .Include(q => q.Subject)
                .FirstOrDefaultAsync(q => q.QuestionBankId == questionBankId);

            await PopulateSyllabusUnitsAsync(questionBankId);
            ViewBag.QuestionBank = qb;
            ViewBag.Difficulties = new[] { "Easy", "Medium", "Hard" };
            ViewBag.BTLevels = new[] { "BT1", "BT2", "BT3", "BT4", "BT5", "BT6" };

            var model = new QuestionBulkEntryViewModel { QuestionBankId = questionBankId };
            model.Questions.Add(new QuestionVM { QuestionBankId = questionBankId, QuestionType = "Text" });

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkCreate(QuestionBulkEntryViewModel model)
        {
            if (!User.IsInRole("Faculty")) return Forbid();

            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: model.QuestionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "QuestionBankHeader");
            }

            var qb = await _context.QuestionBankHeaders
                .Include(q => q.Subject)
                .FirstOrDefaultAsync(q => q.QuestionBankId == model.QuestionBankId);
            
            await PopulateSyllabusUnitsAsync(model.QuestionBankId);
            ViewBag.QuestionBank = qb;
            ViewBag.Difficulties = new[] { "Easy", "Medium", "Hard" };
            ViewBag.BTLevels = new[] { "BT1", "BT2", "BT3", "BT4", "BT5", "BT6" };

            if (model.Questions == null || !model.Questions.Any())
            {
                ModelState.AddModelError(string.Empty, "Please add at least one question.");
                return View(model);
            }

            var userId = _userManager.GetUserId(User);
            var savedCount = 0;
            var duplicateCount = 0;

            var existingQuestionTexts = await _context.Questions
                .Where(q => q.QuestionBankId == model.QuestionBankId)
                .Select(q => q.QuestionText.Trim().ToLower())
                .ToListAsync();

            var hasActiveUnits = await _context.SyllabusUnits.AnyAsync(u => u.SubjectId == qb.SubjectId && u.IsActive);

            for (int i = 0; i < model.Questions.Count; i++)
            {
                var q = model.Questions[i];
                if (string.IsNullOrWhiteSpace(q.QuestionText))
                {
                    ModelState.AddModelError($"Questions[{i}].QuestionText", "Question text is required.");
                    continue;
                }

                var cleanText = q.QuestionText.Trim().ToLower();
                if (existingQuestionTexts.Contains(cleanText))
                {
                    ModelState.AddModelError($"Questions[{i}].QuestionText", "This question already exists in the Question Bank.");
                    duplicateCount++;
                    continue;
                }

                if (hasActiveUnits)
                {
                    if (!q.SyllabusUnitId.HasValue || q.SyllabusUnitId == 0)
                    {
                        ModelState.AddModelError($"Questions[{i}].SyllabusUnitId", "Syllabus unit selection is required.");
                        continue;
                    }
                    else
                    {
                        var isValid = await _context.SyllabusUnits
                            .AnyAsync(u => u.Id == q.SyllabusUnitId.Value && u.SubjectId == qb.SubjectId && u.IsActive);
                        if (!isValid)
                        {
                            ModelState.AddModelError($"Questions[{i}].SyllabusUnitId", "Selected unit is invalid.");
                            continue;
                        }
                    }
                }

                if (q.QuestionType == "MCQ")
                {
                    if (string.IsNullOrWhiteSpace(q.Option1) || string.IsNullOrWhiteSpace(q.Option2))
                    {
                        ModelState.AddModelError($"Questions[{i}].Option1", "At least Option 1 and Option 2 are required for MCQ.");
                        continue;
                    }
                    if (!q.CorrectOption.HasValue || q.CorrectOption < 1 || q.CorrectOption > 4)
                    {
                        ModelState.AddModelError($"Questions[{i}].CorrectOption", "Please select a correct option (1-4).");
                        continue;
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = $"Validation failed on some questions. Duplicate questions skipped: {duplicateCount}";
                return View(model);
            }

            foreach (var q in model.Questions)
            {
                var diagramPath = await SaveDiagramFileAsync(q.DiagramFile);
                var question = new Question
                {
                    QuestionBankId = model.QuestionBankId,
                    QuestionType = q.QuestionType,
                    SyllabusUnitId = q.SyllabusUnitId,
                    BTLevel = q.BTLevel,
                    Difficulty = q.Difficulty,
                    QuestionText = q.QuestionText,
                    Option1 = q.QuestionType == "MCQ" ? q.Option1 : null,
                    Option2 = q.QuestionType == "MCQ" ? q.Option2 : null,
                    Option3 = q.QuestionType == "MCQ" ? q.Option3 : null,
                    Option4 = q.QuestionType == "MCQ" ? q.Option4 : null,
                    CorrectOption = q.QuestionType == "MCQ" ? q.CorrectOption : null,
                    DiagramPath = diagramPath,
                    CreatedById = userId,
                    CreatedDate = DateTime.Now,
                    ModifiedDate = DateTime.Now,
                    IsActive = true
                };
                _context.Questions.Add(question);
                savedCount++;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"{savedCount} questions saved successfully.";
            return RedirectToAction("Index", new { questionBankId = model.QuestionBankId });
        }

        [HttpGet]
        public async Task<IActionResult> Import(int questionBankId)
        {
            if (!User.IsInRole("Faculty")) return Forbid();

            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: questionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "QuestionBankHeader");
            }

            var qb = await _context.QuestionBankHeaders
                .Include(q => q.Subject)
                .FirstOrDefaultAsync(q => q.QuestionBankId == questionBankId);

            ViewBag.QuestionBank = qb;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Import(int questionBankId, IFormFile? document)
        {
            if (!User.IsInRole("Faculty")) return Forbid();

            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: questionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "QuestionBankHeader");
            }

            var qb = await _context.QuestionBankHeaders
                .Include(q => q.Subject)
                .FirstOrDefaultAsync(q => q.QuestionBankId == questionBankId);
            ViewBag.QuestionBank = qb;

            if (document == null || document.Length == 0)
            {
                ModelState.AddModelError(nameof(document), "Please upload a valid document.");
                return View();
            }

            var ext = Path.GetExtension(document.FileName).ToLowerInvariant();
            if (ext != ".pdf" && ext != ".docx")
            {
                ModelState.AddModelError(nameof(document), "Only PDF and DOCX files are allowed.");
                return View();
            }

            if (document.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError(nameof(document), "File size cannot exceed 5 MB.");
                return View();
            }

            try
            {
                string extractedText;
                var textExtractionService = HttpContext.RequestServices.GetRequiredService<TextExtractionService>();
                var questionParserService = HttpContext.RequestServices.GetRequiredService<QuestionParserService>();

                using (var stream = document.OpenReadStream())
                {
                    extractedText = textExtractionService.ExtractText(document.FileName, stream);
                }

                if (string.IsNullOrWhiteSpace(extractedText))
                {
                    ModelState.AddModelError(nameof(document), "Could not extract any text from the uploaded document.");
                    return View();
                }

                var parsedQuestions = questionParserService.ParseQuestions(extractedText);

                if (parsedQuestions == null || !parsedQuestions.Any())
                {
                    TempData["Error"] = "No questions could be automatically identified in the uploaded document. Please check the document format or enter questions manually.";
                    return RedirectToAction(nameof(BulkCreate), new { questionBankId });
                }

                var bulkModel = new QuestionBulkEntryViewModel
                {
                    QuestionBankId = questionBankId,
                    Questions = parsedQuestions
                };

                foreach (var q in bulkModel.Questions)
                {
                    q.QuestionBankId = questionBankId;
                }

                ViewBag.Difficulties = new[] { "Easy", "Medium", "Hard" };
                ViewBag.BTLevels = new[] { "BT1", "BT2", "BT3", "BT4", "BT5", "BT6" };

                TempData["Success"] = $"Successfully parsed {parsedQuestions.Count} questions from the document. Please review and save them below.";
                return View("BulkCreate", bulkModel);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"Error parsing document: {ex.Message}");
                return View();
            }
        }

        private async Task<(FacultyMember? Faculty, string? ErrorMessage)> GetActiveFacultyAndValidateAsync(int? questionBankId = null, int? subjectId = null)
        {
            var userId = _userManager.GetUserId(User);
            var faculty = await _context.FacultyMembers
                .Include(f => f.Department)
                .FirstOrDefaultAsync(f => f.UserId == userId);

            if (faculty == null || !faculty.IsActive)
            {
                return (null, "Teacher is inactive or profile does not exist.");
            }

            if (questionBankId.HasValue)
            {
                var qb = await _context.QuestionBankHeaders
                    .Include(q => q.Subject)
                    .FirstOrDefaultAsync(q => q.QuestionBankId == questionBankId.Value);

                if (qb == null)
                {
                    return (faculty, "Question Bank not found.");
                }

                if (qb.CreatedById != userId)
                {
                    return (faculty, "You do not own this Question Bank.");
                }

                if (qb.Subject == null || !qb.Subject.IsActive || qb.Subject.FacultyMemberId != faculty.Id)
                {
                    return (faculty, "The Subject of this Question Bank is not assigned to you.");
                }

                if (qb.Subject.DepartmentId != faculty.DepartmentId)
                {
                    return (faculty, "Teacher does not belong to the Subject's Faculty.");
                }
            }

            if (subjectId.HasValue)
            {
                var subject = await _context.Subjects
                    .FirstOrDefaultAsync(s => s.Id == subjectId.Value && s.IsActive);

                if (subject == null)
                {
                    return (faculty, "Subject not found.");
                }

                if (subject.FacultyMemberId != faculty.Id)
                {
                    return (faculty, "The Subject is not assigned to you.");
                }

                if (subject.DepartmentId != faculty.DepartmentId)
                {
                    return (faculty, "Teacher does not belong to the Subject's Faculty.");
                }
            }

            return (faculty, null);
        }

        private async Task PopulateSyllabusUnitsAsync(int questionBankId, int? selectedUnitId = null)
        {
            var qb = await _context.QuestionBankHeaders.FirstOrDefaultAsync(q => q.QuestionBankId == questionBankId);
            if (qb != null)
            {
                var units = await _context.SyllabusUnits
                    .Where(u => u.SubjectId == qb.SubjectId && u.IsActive)
                    .OrderBy(u => u.UnitNumber)
                    .Select(u => new { u.Id, Text = $"Unit {u.UnitNumber} - {u.Title}" })
                    .ToListAsync();
                ViewBag.SyllabusUnits = new SelectList(units, "Id", "Text", selectedUnitId);
            }
            else
            {
                ViewBag.SyllabusUnits = new SelectList(new List<object>(), "Id", "Text");
            }
        }

        private async Task<string?> SaveDiagramFileAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0) return null;

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "diagrams");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(file.FileName);
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return "/uploads/diagrams/" + uniqueFileName;
        }
    }
}
