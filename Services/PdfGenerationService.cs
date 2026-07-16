using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using StudentInformationSys.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace StudentInformationSys.Services
{
    public class PdfGenerationService
    {
        public byte[] GenerateQuestionPaperPdf(GeneratedPaper paper, string collegeName, string departmentName, QuestionPaperTemplate? template = null)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    
                    float spacingMultiplier = template != null ? (float)template.SpacingMultiplier : 1.0f;
                    page.Margin(2.2f * spacingMultiplier, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    
                    int bodyFontSize = template != null ? template.BodyFontSize : 11;
                    int headerFontSize = template != null ? template.HeaderFontSize : 14;
                    bool showLabels = template == null || template.ShowMetadataLabels;

                    page.DefaultTextStyle(x => x.FontSize(bodyFontSize).FontFamily("Times New Roman").FontColor(Colors.Black));

                    // Body / Content (Sections and Questions)
                    page.Content().PaddingTop(10 * spacingMultiplier).Column(column =>
                    {
                        // 1. Header (Only on first page, placed at start of Content)
                        column.Item().Column(header =>
                        {
                            // Top Row
                            header.Item().PaddingBottom(10 * spacingMultiplier).Row(row =>
                            {
                                // Left side
                                row.RelativeItem().Column(col =>
                                {
                                    if (showLabels)
                                    {
                                        col.Item().Text($"Total No. of Questions : {paper.Questions.Count}");
                                    }
                                    
                                    var leftText = template != null && !string.IsNullOrEmpty(template.HeaderLeftText)
                                        ? template.HeaderLeftText
                                        : "P-8085";
                                    col.Item().Text(leftText).Bold();
                                });

                                // Right side
                                if (showLabels)
                                {
                                    row.RelativeItem().AlignRight().Column(col =>
                                    {
                                        col.Item().Row(r =>
                                        {
                                            r.RelativeItem().AlignRight().Text("SEAT No. : ").AlignRight();
                                            r.ConstantItem(80).Height(15).Border(0.5f).BorderColor(Colors.Black);
                                        });
                                        col.Item().PaddingTop(3).Text(x =>
                                        {
                                            x.Span("[Total No. of Pages : ");
                                            x.TotalPages();
                                            x.Span("]");
                                        });
                                    });
                                }
                            });

                            // Centered/Aligned University Header Layout with Logo
                            header.Item().Column(headerCol =>
                            {
                                string? logoPath = template?.LogoPath;
                                string logoPosition = template?.LogoPosition ?? "Center";
                                int logoWidth = template?.LogoWidth ?? 60;
                                int logoHeight = template?.LogoHeight ?? 60;

                                string? absoluteLogoPath = null;
                                if (!string.IsNullOrEmpty(logoPath))
                                {
                                    var relativeLogoPath = logoPath.TrimStart('/');
                                    var path = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativeLogoPath);
                                    if (File.Exists(path))
                                    {
                                        absoluteLogoPath = path;
                                    }
                                }

                                IContainer Align(IContainer c)
                                {
                                    if (template?.TextAlignment == "Left") return c.AlignLeft();
                                    if (template?.TextAlignment == "Right") return c.AlignRight();
                                    return c.AlignCenter();
                                }

                                Action<ColumnDescriptor> renderHeaderText = col =>
                                {
                                    // [6129]-121 (HeaderRightText or default)
                                    var rightText = template != null && !string.IsNullOrEmpty(template.HeaderRightText)
                                        ? template.HeaderRightText
                                        : "[6129]-121";
                                    Align(col.Item()).Text(rightText).Bold().FontSize(headerFontSize - 2);

                                    // M.A. (Part-I) -> Degree + (ClassYear)
                                    var degree = paper.Subject?.Course?.Name?.Split(' ').FirstOrDefault() ?? "M.A.";
                                    var part = !string.IsNullOrEmpty(paper.ClassYear) ? $"({paper.ClassYear})" : "(Part-I)";
                                    Align(col.Item()).Text($"{degree} {part}").Bold().FontSize(headerFontSize - 3);

                                    // ENGLISH -> Branch / Department in UPPERCASE
                                    var branchName = paper.Subject?.Branch?.Name?.ToUpper()
                                        ?? paper.Subject?.Course?.Name?.ToUpper()
                                        ?? "ENGLISH";
                                    Align(col.Item()).Text(branchName).Bold().FontSize(headerFontSize - 2);

                                    // Course Code : Course Name -> Subject Code : Subject Name
                                    var subjectCode = paper.Subject?.Code ?? "10601";
                                    var subjectName = paper.Subject?.Name ?? "English Literature";
                                    Align(col.Item()).Text($"{subjectCode} : {subjectName}").Bold().FontSize(headerFontSize - 3);

                                    // Semester
                                    var semName = paper.Semester?.Name ?? "Semester - I";
                                    Align(col.Item()).Text($"({semName})").FontSize(headerFontSize - 4);
                                };

                                if (absoluteLogoPath != null && logoPosition == "Left")
                                {
                                    headerCol.Item().Row(row =>
                                    {
                                        row.ConstantItem(logoWidth).Height(logoHeight).Image(absoluteLogoPath);
                                        row.RelativeItem().PaddingLeft(12).Column(renderHeaderText);
                                    });
                                }
                                else if (absoluteLogoPath != null && logoPosition == "Right")
                                {
                                    headerCol.Item().Row(row =>
                                    {
                                        row.RelativeItem().PaddingRight(12).Column(renderHeaderText);
                                        row.ConstantItem(logoWidth).Height(logoHeight).Image(absoluteLogoPath);
                                    });
                                }
                                else // Center logo or logo not present
                                {
                                    if (absoluteLogoPath != null && logoPosition == "Center")
                                    {
                                        headerCol.Item().AlignCenter().Width(logoWidth).Height(logoHeight).Image(absoluteLogoPath);
                                        headerCol.Item().PaddingTop(6 * spacingMultiplier);
                                    }
                                    headerCol.Item().Column(renderHeaderText);
                                }
                            });

                            // Time & Marks Row
                            header.Item().PaddingTop(10 * spacingMultiplier);

                            // Top Divider
                            if (template?.DividerStyle == "Dotted")
                            {
                                header.Item().AlignCenter().Text("....................................................................................................................................................................").FontSize(10).FontColor(Colors.Black);
                            }
                            else if (template?.DividerStyle != "None")
                            {
                                header.Item().LineHorizontal(1f).LineColor(Colors.Black);
                            }

                            // Time & Marks Content Row
                            header.Item().PaddingTop(6 * spacingMultiplier).PaddingBottom(6 * spacingMultiplier).Row(row =>
                            {
                                // Left: Time
                                var hours = paper.DurationMinutes / 60.0;
                                var durationText = hours % 1 == 0 ? $"{hours:0} Hours" : $"{hours:0.0} Hours";
                                if (paper.DurationMinutes < 60) durationText = $"{paper.DurationMinutes} Minutes";
                                
                                var timeText = showLabels ? $"Time : {durationText}" : durationText;
                                row.RelativeItem().Text(timeText).Bold().Italic();

                                // Right: Max. Marks
                                var marksText = showLabels ? $"Max. Marks : {paper.TotalMarks}" : $"{paper.TotalMarks} Marks";
                                row.RelativeItem().AlignRight().Text(marksText).Bold().Italic();
                            });

                            // Bottom Divider
                            if (template?.DividerStyle == "Dotted")
                            {
                                header.Item().AlignCenter().Text("....................................................................................................................................................................").FontSize(10).FontColor(Colors.Black);
                            }
                            else if (template?.DividerStyle != "None")
                            {
                                header.Item().LineHorizontal(1f).LineColor(Colors.Black);
                            }

                            // Instructions Section
                            header.Item().PaddingTop(10 * spacingMultiplier).Column(col =>
                            {
                                col.Item().Text("Instructions to the candidates :").Bold();

                                var instructionsList = new List<string>();
                                if (template != null && !string.IsNullOrEmpty(template.Instructions))
                                {
                                    var lines = template.Instructions.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
                                    foreach (var line in lines)
                                    {
                                        if (!string.IsNullOrWhiteSpace(line))
                                            instructionsList.Add(line.Trim());
                                    }
                                }

                                if (!instructionsList.Any())
                                {
                                    instructionsList.AddRange(new[]
                                    {
                                        "1) All questions are compulsory.",
                                        "2) All questions carry equal marks.",
                                        "3) Figures to the right indicate full marks.",
                                        "4) Assume suitable data wherever necessary.",
                                        "5) Use of calculator is permitted if applicable."
                                    });
                                }

                                foreach (var inst in instructionsList)
                                {
                                    col.Item().PaddingLeft(15).PaddingTop(2 * spacingMultiplier).Text(inst);
                                }
                            });
                        });

                        column.Item().PaddingTop(15 * spacingMultiplier); // Add spacing before questions
                        var groupedQuestions = paper.Questions
                            .GroupBy(q => q.Section)
                            .OrderBy(g => g.Key)
                            .ToList();

                        foreach (var group in groupedQuestions)
                        {
                            column.Item().PaddingBottom(12 * spacingMultiplier).Column(sectionCol =>
                            {
                                var sectionHeader = group.Key.ToUpper();
                                var patternSection = paper.Pattern?.Sections?.FirstOrDefault(s => s.SectionName == group.Key);
                                if (patternSection != null)
                                {
                                    if (patternSection.AttemptQuestions < patternSection.QuestionCount)
                                    {
                                        sectionHeader = $"{sectionHeader} (Answer any {patternSection.AttemptQuestions} out of {patternSection.QuestionCount} questions)";
                                    }
                                    else
                                    {
                                        sectionHeader = $"{sectionHeader} (Answer all {patternSection.QuestionCount} questions)";
                                    }
                                }
                                sectionCol.Item().Text(sectionHeader).Bold().FontSize(bodyFontSize + 1).Underline();

                                int qNum = 1;
                                foreach (var pq in group.OrderBy(x => x.DisplayOrder))
                                {
                                    var q = pq.Question;
                                    if (q == null) continue;

                                    sectionCol.Item().PaddingTop(8 * spacingMultiplier).Grid(qGrid =>
                                    {
                                        qGrid.Columns(12);

                                        // Question number and text
                                        qGrid.Item(10).Text(x =>
                                        {
                                            x.Span($"Q{qNum}. ").Bold();
                                            x.Span(q.QuestionText);
                                        });

                                        // Marks aligned to the right
                                        string questionMarks = showLabels ? $"({pq.MarksPerQuestion} Marks)" : $"({pq.MarksPerQuestion})";
                                        qGrid.Item(2).AlignRight().Text(questionMarks).Italic().FontSize(bodyFontSize - 1);
                                    });

                                    // Display Diagram if present
                                    if (!string.IsNullOrEmpty(q.DiagramPath))
                                    {
                                        var relativePath = q.DiagramPath.TrimStart('/');
                                        var absolutePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath);
                                        if (File.Exists(absolutePath))
                                        {
                                            sectionCol.Item().PaddingLeft(20).PaddingTop(6 * spacingMultiplier).MaxWidth(200).Image(absolutePath);
                                        }
                                    }

                                    // Display MCQ options
                                    if (string.Equals(q.QuestionType, "MCQ", StringComparison.OrdinalIgnoreCase))
                                    {
                                        sectionCol.Item().PaddingLeft(20).PaddingTop(4 * spacingMultiplier).Grid(optionsGrid =>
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

                    // Footer
                    page.Footer().Column(footer =>
                    {
                        footer.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                        footer.Item().PaddingTop(5).Grid(grid =>
                        {
                            grid.Columns(2);
                            string footerText = template != null && !string.IsNullOrEmpty(template.FooterText) 
                                ? template.FooterText 
                                : "Generated Automatically";
                            
                            grid.Item().Text(footerText).FontSize(9).Italic().FontColor(Colors.Grey.Medium);
                            
                            if (template == null || template.ShowPageNumbers)
                            {
                                grid.Item().AlignRight().Text(x =>
                                {
                                    x.CurrentPageNumber();
                                    x.Span(" of ");
                                    x.TotalPages();
                                });
                            }
                        });
                    });
                });
            });

            return document.GeneratePdf();
        }
    }
}
