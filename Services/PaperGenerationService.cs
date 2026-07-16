using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace StudentInformationSys.Services
{
    public class PaperGenerationService
    {
        private readonly ApplicationDbContext _context;
        private readonly QuestionSelectionService _selectionService;
        private readonly PdfGenerationService _pdfService;
        private readonly IWebHostEnvironment _env;

        public PaperGenerationService(
            ApplicationDbContext context,
            QuestionSelectionService selectionService,
            PdfGenerationService pdfService,
            IWebHostEnvironment env)
        {
            _context = context;
            _selectionService = selectionService;
            _pdfService = pdfService;
            _env = env;
        }

        public async Task<GeneratedPaper> GeneratePaperAsync(
            int patternId, 
            int academicYearId, 
            string paperName, 
            string examDateString, 
            string? regulation,
            string userId,
            string? setName = null)
        {
            // 1. Fetch pattern metadata
            var pattern = await _context.PaperPatterns
                .Include(p => p.Sections)
                .Include(p => p.Subject).ThenInclude(s => s.Course)
                .Include(p => p.Department).ThenInclude(d => d.College)
                .FirstOrDefaultAsync(p => p.Id == patternId);

            if (pattern == null)
            {
                throw new ArgumentException("Paper pattern not found.");
            }

            // 2. Stage 1: Select Questions
            var alreadySelectedIds = new List<int>();
            var paperQuestions = new List<GeneratedPaperQuestion>();

            foreach (var section in pattern.Sections.OrderBy(s => s.SectionName))
            {
                var questions = await _selectionService.SelectQuestionsForSectionAsync(
                    pattern.SubjectId,
                    pattern.SemesterId,
                    section,
                    alreadySelectedIds);

                int order = 1;
                foreach (var q in questions)
                {
                    alreadySelectedIds.Add(q.QuestionId);
                    paperQuestions.Add(new GeneratedPaperQuestion
                    {
                        QuestionId = q.QuestionId,
                        Section = section.SectionName,
                        DisplayOrder = order++,
                        MarksPerQuestion = section.MarksPerQuestion
                    });
                }
            }

            // 3. Create GeneratedPaper model
            var generatedPaper = new GeneratedPaper
            {
                PatternId = pattern.Id,
                PaperName = paperName,
                SetName = setName,
                SubjectId = pattern.SubjectId,
                SemesterId = pattern.SemesterId,
                AcademicYearId = academicYearId,
                TotalMarks = pattern.TotalMarks,
                DurationMinutes = pattern.DurationMinutes,
                ExamDateString = examDateString,
                ClassYear = pattern.ClassYear,
                Regulation = regulation ?? pattern.Regulation,
                GeneratedById = userId,
                GeneratedDate = DateTime.Now,
                Questions = paperQuestions
            };

            // Set temporary navigation values for PDF builder
            generatedPaper.Subject = pattern.Subject;
            generatedPaper.Semester = await _context.Semesters.FindAsync(pattern.SemesterId);
            generatedPaper.AcademicYear = await _context.AcademicYears.FindAsync(academicYearId);

            foreach (var pq in paperQuestions)
            {
                pq.Question = await _context.Questions.FindAsync(pq.QuestionId);
            }

            // 4. Stage 2: Render PDF
            string collegeName = pattern.Department?.College?.Name ?? "Institution Name";
            string departmentName = pattern.Department?.Name ?? "Faculty Name";
            int collegeId = pattern.Department?.CollegeId ?? 0;
            var template = await _context.QuestionPaperTemplates.FirstOrDefaultAsync(t => t.CollegeId == collegeId);

            var pdfBytes = _pdfService.GenerateQuestionPaperPdf(generatedPaper, collegeName, departmentName, template);

            // 5. Save file physically to wwwroot
            string relativeFolder = "/pdfs/generated_papers/";
            string physicalFolder = Path.Combine(_env.WebRootPath, "pdfs", "generated_papers");
            if (!Directory.Exists(physicalFolder))
            {
                Directory.CreateDirectory(physicalFolder);
            }

            string setPart = string.IsNullOrEmpty(setName) ? "" : $"_set_{setName}";
            string filename = $"qp_{pattern.Id}_{DateTime.Now:yyyyMMddHHmmss}{setPart}_{Guid.NewGuid().ToString().Substring(0, 5)}.pdf";
            string physicalPath = Path.Combine(physicalFolder, filename);

            await File.WriteAllBytesAsync(physicalPath, pdfBytes);

            generatedPaper.PDFPath = Path.Combine(relativeFolder, filename).Replace('\\', '/');

            // Clear temporary navigation values to prevent database save issues
            generatedPaper.Subject = null;
            generatedPaper.Semester = null;
            generatedPaper.AcademicYear = null;
            foreach (var pq in paperQuestions)
            {
                pq.Question = null;
            }

            // 6. DB write
            _context.GeneratedPapers.Add(generatedPaper);
            await _context.SaveChangesAsync();

            return generatedPaper;
        }

        public async Task RegeneratePaperPdfAsync(int paperId)
        {
            var paper = await _context.GeneratedPapers
                .Include(g => g.Pattern).ThenInclude(p => p.Sections)
                .Include(g => g.Subject).ThenInclude(s => s.Course).ThenInclude(c => c.Department).ThenInclude(d => d.College)
                .Include(g => g.Semester)
                .Include(g => g.AcademicYear)
                .Include(g => g.Questions).ThenInclude(q => q.Question)
                .FirstOrDefaultAsync(g => g.Id == paperId);

            if (paper == null) return;

            string collegeName = paper.Subject?.Department?.College?.Name ?? "Institution Name";
            string departmentName = paper.Subject?.Department?.Name ?? "Faculty Name";
            int collegeId = paper.Subject?.Department?.CollegeId ?? 0;
            var template = await _context.QuestionPaperTemplates.FirstOrDefaultAsync(t => t.CollegeId == collegeId);

            var pdfBytes = _pdfService.GenerateQuestionPaperPdf(paper, collegeName, departmentName, template);

            string physicalFolder = Path.Combine(_env.WebRootPath, "pdfs", "generated_papers");
            if (!Directory.Exists(physicalFolder))
            {
                Directory.CreateDirectory(physicalFolder);
            }

            string filename = Path.GetFileName(paper.PDFPath);
            string physicalPath = Path.Combine(physicalFolder, filename);

            await File.WriteAllBytesAsync(physicalPath, pdfBytes);
        }
    }
}
