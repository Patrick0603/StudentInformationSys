using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using StudentInformationSys.Models;
using System.IO;
using System.Linq;

namespace StudentInformationSys.Services
{
    public class PdfGenerationService
    {
        public byte[] GenerateQuestionPaperPdf(GeneratedPaper paper, string collegeName, string departmentName)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(11).FontFamily("Arial"));

                    // 1. Header
                    page.Header().Column(header =>
                    {
                        header.Item().Text(collegeName).Bold().FontSize(15).AlignCenter();
                        header.Item().Text($"DEPARTMENT OF {departmentName.ToUpper()}").Bold().FontSize(11).AlignCenter();
                        header.Item().Text(paper.PaperName.ToUpper()).Bold().FontSize(12).AlignCenter();
                        header.Item().PaddingTop(8).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                        
                        // Metadata table
                        header.Item().PaddingTop(6).Grid(grid =>
                        {
                            grid.Columns(2);
                            
                            grid.Item().Text(x =>
                            {
                                x.Span("Subject: ").Bold();
                                x.Span(paper.Subject?.Name ?? "");
                            });
                            grid.Item().AlignRight().Text(x =>
                            {
                                x.Span("Marks: ").Bold();
                                x.Span(paper.TotalMarks.ToString());
                            });
                            
                            grid.Item().Text(x =>
                            {
                                x.Span("Course: ").Bold();
                                x.Span(paper.Subject?.Course?.Name ?? "");
                            });
                            grid.Item().AlignRight().Text(x =>
                            {
                                x.Span("Duration: ").Bold();
                                x.Span($"{paper.DurationMinutes} Minutes");
                            });

                            grid.Item().Text(x =>
                            {
                                x.Span("Semester: ").Bold();
                                x.Span(paper.Semester?.Name ?? "");
                            });
                            grid.Item().AlignRight().Text(x =>
                            {
                                x.Span("Date: ").Bold();
                                x.Span(paper.ExamDateString ?? "___________");
                            });
                        });

                        header.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                    });

                    // 2. Body / Content (Sections and Questions)
                    page.Content().PaddingTop(15).Column(column =>
                    {
                        var groupedQuestions = paper.Questions
                            .GroupBy(q => q.Section)
                            .OrderBy(g => g.Key)
                            .ToList();

                        foreach (var group in groupedQuestions)
                        {
                            column.Item().PaddingBottom(12).Column(sectionCol =>
                            {
                                sectionCol.Item().Text(group.Key.ToUpper()).Bold().FontSize(12).Underline();

                                int qNum = 1;
                                foreach (var pq in group.OrderBy(x => x.DisplayOrder))
                                {
                                    var q = pq.Question;
                                    if (q == null) continue;

                                    sectionCol.Item().PaddingTop(8).Grid(qGrid =>
                                    {
                                        qGrid.Columns(12);

                                        // Question number and text
                                        qGrid.Item(10).Text(x =>
                                        {
                                            x.Span($"Q{qNum}. ").Bold();
                                            x.Span(q.QuestionText);
                                        });

                                        // Marks aligned to the right
                                        qGrid.Item(2).AlignRight().Text($"({pq.MarksPerQuestion} Marks)").Italic().FontSize(10);
                                    });

                                    // Display MCQ options
                                    if (string.Equals(q.QuestionType, "MCQ", StringComparison.OrdinalIgnoreCase))
                                    {
                                        sectionCol.Item().PaddingLeft(20).PaddingTop(4).Grid(optionsGrid =>
                                        {
                                            optionsGrid.Columns(2);
                                            optionsGrid.Item().Text($"A) {q.Option1}");
                                            optionsGrid.Item().Text($"B) {q.Option2}");
                                            optionsGrid.Item().Text($"C) {q.Option3}");
                                            optionsGrid.Item().Text($"D) {q.Option4}");
                                        });
                                    }

                                    qNum++;
                                }
                            });
                        }
                    });

                    // 3. Footer
                    page.Footer().Column(footer =>
                    {
                        footer.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                        footer.Item().PaddingTop(5).Grid(grid =>
                        {
                            grid.Columns(2);
                            grid.Item().Text("Generated Automatically").FontSize(9).Italic().FontColor(Colors.Grey.Medium);
                            grid.Item().AlignRight().Text(x =>
                            {
                                x.CurrentPageNumber();
                                x.Span(" of ");
                                x.TotalPages();
                            });
                        });
                    });
                });
            });

            return document.GeneratePdf();
        }
    }
}
