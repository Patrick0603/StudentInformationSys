using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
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
    public class AIQuestionGenerationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly TextExtractionService _textExtractionService;
        private readonly AIQuestionGenerationService _aiGenerationService;

        public AIQuestionGenerationController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            TextExtractionService textExtractionService,
            AIQuestionGenerationService aiGenerationService)
        {
            _context = context;
            _userManager = userManager;
            _textExtractionService = textExtractionService;
            _aiGenerationService = aiGenerationService;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int? questionBankId = null)
        {
            var validation = await GetActiveFacultyAndValidateAsync();
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction("Index", "Home");
            }

            var faculty = validation.Faculty!;
            var userId = _userManager.GetUserId(User);

            var hasAssignedSubjects = await _context.Subjects
                .AnyAsync(s => s.FacultyMemberId == faculty.Id && s.IsActive && s.DepartmentId == faculty.DepartmentId);
            ViewBag.HasAssignedSubjects = hasAssignedSubjects;

            var questionBanks = await _context.QuestionBankHeaders
                .Include(q => q.Subject)
                .Include(q => q.Semester)
                .Where(q => q.CreatedById == userId && q.IsActive 
                            && q.Subject!.FacultyMemberId == faculty.Id 
                            && q.Subject.DepartmentId == faculty.DepartmentId)
                .OrderBy(q => q.Name)
                .ToListAsync();

            ViewBag.QuestionBanks = questionBanks;
            ViewBag.Difficulties = new[] { "Easy", "Medium", "Hard" };
            ViewBag.BTLevels = new[] { "BT1", "BT2", "BT3", "BT4", "BT5", "BT6" };

            var viewModel = new AIQuestionGenerationViewModel();
            if (questionBankId.HasValue && questionBanks.Any(q => q.QuestionBankId == questionBankId.Value))
            {
                viewModel.QuestionBankId = questionBankId.Value;
            }

            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> ExtractTextAndTopics(IFormFile document)
        {
            if (!User.IsInRole("Faculty")) return Forbid();

            if (document == null || document.Length == 0)
            {
                return Json(new { success = false, message = "Please upload a valid document." });
            }

            var ext = Path.GetExtension(document.FileName).ToLowerInvariant();
            if (ext != ".pdf" && ext != ".docx")
            {
                return Json(new { success = false, message = "Only PDF and DOCX files are allowed." });
            }

            if (document.Length > 5 * 1024 * 1024)
            {
                return Json(new { success = false, message = "File size cannot exceed 5 MB." });
            }

            try
            {
                string extractedText;
                using (var stream = document.OpenReadStream())
                {
                    extractedText = _textExtractionService.ExtractText(document.FileName, stream);
                }

                if (string.IsNullOrWhiteSpace(extractedText))
                {
                    return Json(new { success = false, message = "Could not extract any text from the uploaded document." });
                }

                // AI call to extract topics
                var topics = await _aiGenerationService.ExtractTopicsFromTextAsync(extractedText);

                return Json(new { success = true, extractedText, topics });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(AIQuestionGenerationViewModel model)
        {
            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: model.QuestionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction(nameof(Create));
            }

            var faculty = validation.Faculty!;
            var userId = _userManager.GetUserId(User);

            // Populate question banks in case we need to reload the view on validation error
            var questionBanks = await _context.QuestionBankHeaders
                .Include(q => q.Subject)
                .Include(q => q.Semester)
                .Where(q => q.CreatedById == userId && q.IsActive 
                            && q.Subject!.FacultyMemberId == faculty.Id
                            && q.Subject.DepartmentId == faculty.DepartmentId)
                .OrderBy(q => q.Name)
                .ToListAsync();
            ViewBag.QuestionBanks = questionBanks;
            ViewBag.Difficulties = new[] { "Easy", "Medium", "Hard" };
            ViewBag.BTLevels = new[] { "BT1", "BT2", "BT3", "BT4", "BT5", "BT6" };

            // Manual validation checks
            if (model.QuestionBankId == 0)
            {
                ModelState.AddModelError(nameof(model.QuestionBankId), "Please select a Question Bank.");
            }

            var qb = await _context.QuestionBankHeaders
                .Include(q => q.Subject)
                .Include(q => q.Semester)
                .FirstOrDefaultAsync(q => q.QuestionBankId == model.QuestionBankId);

            if (qb == null)
            {
                ModelState.AddModelError(nameof(model.QuestionBankId), "Question Bank not found.");
            }
            else if (model.SyllabusUnitId.HasValue && model.SyllabusUnitId.Value > 0)
            {
                var unitValid = await _context.SyllabusUnits
                    .AnyAsync(u => u.Id == model.SyllabusUnitId.Value && u.SubjectId == qb.SubjectId && u.IsActive);
                if (!unitValid)
                {
                    ModelState.AddModelError(nameof(model.SyllabusUnitId), "Selected unit is invalid or belongs to another subject.");
                }
            }

            if (model.GenerationMode == "Document")
            {
                if (string.IsNullOrWhiteSpace(model.ExtractedText) && (model.Document == null || model.Document.Length == 0))
                {
                    ModelState.AddModelError(nameof(model.Document), "Please upload a valid document.");
                }
            }
            else // Topic
            {
                if (string.IsNullOrWhiteSpace(model.Topic))
                {
                    ModelState.AddModelError(nameof(model.Topic), "Please enter a Topic Name.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View("Create", model);
            }

            try
            {
                List<GeneratedQuestionItemViewModel> questions;

                // Load existing question texts in this bank to avoid duplicates
                var existingQuestionTexts = await _context.Questions
                    .Where(q => q.QuestionBankId == model.QuestionBankId)
                    .Select(q => q.QuestionText.Trim().ToLower())
                    .ToListAsync();

                string? syllabusUnitInfo = null;
                if (model.SyllabusUnitId.HasValue && model.SyllabusUnitId.Value > 0)
                {
                    var unitObj = await _context.SyllabusUnits.FindAsync(model.SyllabusUnitId.Value);
                    if (unitObj != null)
                    {
                        syllabusUnitInfo = $"Unit {unitObj.UnitNumber} - {unitObj.Title}";
                    }
                }

                if (model.GenerationMode == "Document")
                {
                    string extractedText = model.ExtractedText ?? "";
                    if (string.IsNullOrWhiteSpace(extractedText) && model.Document != null)
                    {
                        using (var stream = model.Document.OpenReadStream())
                        {
                            extractedText = _textExtractionService.ExtractText(model.Document.FileName, stream);
                        }
                    }

                    if (string.IsNullOrWhiteSpace(extractedText))
                    {
                        ModelState.AddModelError(nameof(model.Document), "Could not extract any text from the uploaded document.");
                        return View("Create", model);
                    }

                    model.ExtractedText = extractedText;

                    // AI Generation call
                    questions = await _aiGenerationService.GenerateQuestionsAsync(
                        extractedText, 
                        model.NumQuestions, 
                        model.QuestionType, 
                        model.Topic, 
                        model.BTLevel, 
                        model.Difficulty, 
                        null,
                        existingQuestionTexts,
                        syllabusUnitInfo,
                        model.GenerateDiagramQuestions);
                }
                else // Topic mode
                {
                    questions = await _aiGenerationService.GenerateQuestionsByTopicAsync(
                        model.Topic!, 
                        model.BTLevel!, 
                        model.Difficulty!, 
                        model.NumQuestions, 
                        model.QuestionType,
                        existingQuestionTexts,
                        syllabusUnitInfo,
                        model.GenerateDiagramQuestions);
                }

                var activeUnits = await _context.SyllabusUnits
                    .Where(u => u.SubjectId == qb!.SubjectId && u.IsActive)
                    .OrderBy(u => u.UnitNumber)
                    .ToListAsync();

                // Verify and tag duplicates, and map SyllabusUnitId
                foreach (var q in questions)
                {
                    var cleanText = q.QuestionText.Trim().ToLower();
                    if (existingQuestionTexts.Contains(cleanText))
                    {
                        q.IsSelected = false; // Uncheck duplicates
                    }

                    if (model.SyllabusUnitId.HasValue && model.SyllabusUnitId.Value > 0)
                    {
                        q.SyllabusUnitId = model.SyllabusUnitId.Value;
                    }
                    else if (!string.IsNullOrWhiteSpace(q.Unit))
                    {
                        var matchedUnit = activeUnits.FirstOrDefault(u => 
                            u.UnitNumber.ToString() == q.Unit.Trim() ||
                            $"unit {u.UnitNumber}" == q.Unit.Trim().ToLower() ||
                            u.Title.Equals(q.Unit.Trim(), StringComparison.OrdinalIgnoreCase) ||
                            q.Unit.Trim().Contains(u.Title, StringComparison.OrdinalIgnoreCase));
                        
                        if (matchedUnit != null)
                        {
                            q.SyllabusUnitId = matchedUnit.Id;
                        }
                    }

                    // Assign temporary diagrams for diagram-based questions
                    if (!string.IsNullOrWhiteSpace(q.DiagramPrompt) || cleanText.Contains("diagram") || cleanText.Contains("schematic") || cleanText.Contains("figure"))
                    {
                        var tempDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "temp");
                        if (!Directory.Exists(tempDir))
                        {
                            Directory.CreateDirectory(tempDir);
                        }

                        // Determine which seed to use
                        var seedFile = "circuit_diagram.png";
                        var promptLower = (q.DiagramPrompt ?? "").ToLower() + " " + cleanText;
                        if (promptLower.Contains("tree") || promptLower.Contains("node") || promptLower.Contains("search"))
                        {
                            seedFile = "binary_tree_diagram.png";
                        }
                        else if (promptLower.Contains("database") || promptLower.Contains("schema") || promptLower.Contains("table") || promptLower.Contains("relation"))
                        {
                            seedFile = "db_schema_diagram.png";
                        }

                        var sourcePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "diagrams", seedFile);
                        if (System.IO.File.Exists(sourcePath))
                        {
                            var uniqueName = Guid.NewGuid().ToString() + "_" + seedFile;
                            var destPath = Path.Combine(tempDir, uniqueName);
                            System.IO.File.Copy(sourcePath, destPath, true);
                            q.DiagramPath = "/uploads/temp/" + uniqueName;
                        }
                    }
                }

                var reviewModel = new GeneratedQuestionViewModel
                {
                    QuestionBankId = model.QuestionBankId,
                    SubjectName = qb!.Subject?.Name,
                    SemesterName = qb.Semester?.Name ?? qb.Subject?.Semester?.Name,
                    GenerationMode = model.GenerationMode,
                    Topic = model.Topic,
                    ExtractedText = model.ExtractedText,
                    BTLevel = model.BTLevel,
                    Difficulty = model.Difficulty,
                    QuestionType = model.QuestionType,
                    SyllabusUnitId = model.SyllabusUnitId,
                    Questions = questions
                };

                ViewBag.SyllabusUnits = new SelectList(
                    activeUnits.Select(u => new { u.Id, Text = $"Unit {u.UnitNumber} - {u.Title}" }),
                    "Id", "Text");

                return View("Review", reviewModel);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"Error during question generation: {ex.Message}");
                return View("Create", model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> RegenerateQuestion([FromBody] RegenerateQuestionRequest request)
        {
            if (!User.IsInRole("Faculty")) return Forbid();

            try
            {
                // Gather existing texts to avoid duplicates
                var existingTexts = await _context.Questions
                    .Where(q => q.QuestionBankId == request.QuestionBankId)
                    .Select(q => q.QuestionText.Trim().ToLower())
                    .ToListAsync();

                if (request.OtherQuestions != null)
                {
                    foreach (var text in request.OtherQuestions)
                    {
                        if (!string.IsNullOrWhiteSpace(text))
                        {
                            existingTexts.Add(text.Trim().ToLower());
                        }
                    }
                }

                List<GeneratedQuestionItemViewModel> newQuestions;

                if (request.GenerationMode == "Document")
                {
                    if (string.IsNullOrWhiteSpace(request.ExtractedText))
                    {
                        return Json(new { success = false, message = "Extracted text is missing." });
                    }

                    newQuestions = await _aiGenerationService.GenerateQuestionsAsync(
                        request.ExtractedText,
                        1,
                        request.QuestionType ?? "All",
                        request.Topic,
                        request.BTLevel,
                        request.Difficulty,
                        null,
                        existingTexts);
                }
                else // Topic
                {
                    if (string.IsNullOrWhiteSpace(request.Topic))
                    {
                        return Json(new { success = false, message = "Topic name is missing." });
                    }

                    newQuestions = await _aiGenerationService.GenerateQuestionsByTopicAsync(
                        request.Topic,
                        request.BTLevel ?? "BT1",
                        request.Difficulty ?? "Medium",
                        1,
                        request.QuestionType ?? "All",
                        existingTexts);
                }

                if (newQuestions != null && newQuestions.Any())
                {
                    return Json(new { success = true, question = newQuestions.First() });
                }

                return Json(new { success = false, message = "Could not generate a new question." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveAndSave(GeneratedQuestionViewModel model)
        {
            var validation = await GetActiveFacultyAndValidateAsync(questionBankId: model.QuestionBankId);
            if (validation.ErrorMessage != null)
            {
                TempData["Error"] = validation.ErrorMessage;
                return RedirectToAction(nameof(Create));
            }

            var userId = _userManager.GetUserId(User);

            if (model.Questions == null || !model.Questions.Any(q => q.IsSelected))
            {
                TempData["Error"] = "Please select at least one question to save.";
                return View("Review", model);
            }

            // Get existing question texts in this bank to prevent duplicates
            var existingQuestionTexts = await _context.Questions
                .Where(q => q.QuestionBankId == model.QuestionBankId)
                .Select(q => q.QuestionText.Trim().ToLower())
                .ToListAsync();

            var savedCount = 0;
            var duplicateCount = 0;

            // Save selected questions
            foreach (var q in model.Questions)
            {
                if (!q.IsSelected) continue;

                var cleanText = q.QuestionText.Trim().ToLower();
                if (existingQuestionTexts.Contains(cleanText))
                {
                    duplicateCount++;
                    continue; // Skip duplicate question text
                }

                var finalDiagramPath = q.DiagramPath;
                if (!string.IsNullOrEmpty(q.DiagramPath) && q.DiagramPath.StartsWith("/uploads/temp/"))
                {
                    var tempFileRelative = q.DiagramPath.TrimStart('/');
                    var tempFileAbsolute = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", tempFileRelative);
                    if (System.IO.File.Exists(tempFileAbsolute))
                    {
                        var diagramsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "diagrams");
                        if (!Directory.Exists(diagramsDir))
                        {
                            Directory.CreateDirectory(diagramsDir);
                        }

                        var fileName = Path.GetFileName(tempFileAbsolute);
                        var destFileAbsolute = Path.Combine(diagramsDir, fileName);
                        System.IO.File.Copy(tempFileAbsolute, destFileAbsolute, true);
                        finalDiagramPath = "/uploads/diagrams/" + fileName;

                        // Optionally delete temp file
                        try { System.IO.File.Delete(tempFileAbsolute); } catch {}
                    }
                }

                var question = new Question
                {
                    QuestionBankId = model.QuestionBankId,
                    QuestionType = q.QuestionType,
                    SyllabusUnitId = q.SyllabusUnitId,
                    BTLevel = q.BTLevel,
                    Difficulty = q.Difficulty,
                    QuestionText = q.QuestionText,
                    Option1 = q.Option1,
                    Option2 = q.Option2,
                    Option3 = q.Option3,
                    Option4 = q.Option4,
                    CorrectOption = q.CorrectOption,
                    DiagramPath = finalDiagramPath,
                    CreatedById = userId,
                    CreatedDate = DateTime.Now,
                    ModifiedDate = DateTime.Now,
                    IsActive = true
                };

                _context.Questions.Add(question);
                existingQuestionTexts.Add(cleanText); // Prevent duplicates inside the same batch
                savedCount++;
            }

            await _context.SaveChangesAsync();
            if (duplicateCount > 0)
            {
                TempData["Success"] = $"{savedCount} questions approved and saved. {duplicateCount} duplicate questions were skipped.";
            }
            else
            {
                TempData["Success"] = "Questions approved and saved successfully.";
            }

            return RedirectToAction("Index", "Question", new { questionBankId = model.QuestionBankId });
        }

        public class RegenerateQuestionRequest
        {
            public int QuestionBankId { get; set; }
            public string GenerationMode { get; set; } = "Topic";
            public string? Topic { get; set; }
            public string? ExtractedText { get; set; }
            public string? BTLevel { get; set; }
            public string? Difficulty { get; set; }
            public string? QuestionType { get; set; }
            public List<string>? OtherQuestions { get; set; }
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
    }
}
