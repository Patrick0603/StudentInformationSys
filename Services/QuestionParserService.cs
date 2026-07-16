using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using StudentInformationSys.Models.ViewModels;

namespace StudentInformationSys.Services
{
    public class QuestionParserService
    {
        public List<QuestionVM> ParseQuestions(string text)
        {
            var questions = new List<QuestionVM>();
            if (string.IsNullOrWhiteSpace(text)) return questions;

            // Split text into lines
            var lines = text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            
            // Regex to match question starts: e.g. "1. ", "Q2) ", "Question 3: ", "10. ", "Q1 ", "Question 1 "
            var questionStartRegex = new Regex(@"^\s*(?:(?:Q(?:uestion|ue)?\s*\.?\s*)?(\d+)\s*[.:)]|(?:Q(?:uestion|ue)?\s*\.?\s*)(\d+)\s+)(.*)$", RegexOptions.IgnoreCase);
            
            // Regex to match option starts: e.g. "A. ", "b) ", "(c) ", "1. " (if within a question and not a new question)
            var optionRegex = new Regex(@"^\s*[(\[]?([A-D]|[a-d])[.)\]]\s*(.*)$");
            
            // Regex to match marks in brackets/parentheses: e.g. "(5 marks)", "[10]", "[Marks: 2]"
            var marksRegex = new Regex(@"[\[(]\s*(?:marks?|m)?\s*:?\s*(\d+)\s*(?:marks?|m)?\s*[\])]", RegexOptions.IgnoreCase);

            QuestionVM? currentQuestion = null;
            int lastOptionIndex = 0;

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line)) continue;

                // Check if this line is a header, footer or system metadata and skip it
                if (IsHeaderFooterOrMetadata(line)) continue;

                // Check if this line starts a new question
                var questionMatch = questionStartRegex.Match(line);
                if (questionMatch.Success)
                {
                    // Save previous question before starting new one
                    if (currentQuestion != null)
                    {
                        CleanUpQuestion(currentQuestion);
                        questions.Add(currentQuestion);
                    }

                    var questionContent = questionMatch.Groups[3].Value.Trim();

                    currentQuestion = new QuestionVM
                    {
                        QuestionType = "Text", // Default to Text until options are found
                        QuestionText = questionContent,
                        Difficulty = "Medium", // Default
                        BTLevel = "BT1"       // Default
                    };
                    lastOptionIndex = 0;
                    continue;
                }

                // If we are currently tracking a question, check for options or append text
                if (currentQuestion != null)
                {
                    var optionMatch = optionRegex.Match(line);
                    if (optionMatch.Success)
                    {
                        currentQuestion.QuestionType = "MCQ";
                        var optionLabel = optionMatch.Groups[1].Value.ToUpper();
                        var optionText = optionMatch.Groups[2].Value.Trim();

                        // Map A/B/C/D to option 1/2/3/4
                        int optIndex = optionLabel switch
                        {
                            "A" => 1,
                            "B" => 2,
                            "C" => 3,
                            "D" => 4,
                            _ => lastOptionIndex + 1
                        };

                        if (optIndex == 1) currentQuestion.Option1 = optionText;
                        else if (optIndex == 2) currentQuestion.Option2 = optionText;
                        else if (optIndex == 3) currentQuestion.Option3 = optionText;
                        else if (optIndex == 4) currentQuestion.Option4 = optionText;

                        lastOptionIndex = optIndex;
                    }
                    else
                    {
                        // Append to the current question's text if it's not an option
                        // (Only if it doesn't look like page numbers or headers)
                        if (!line.StartsWith("page", StringComparison.OrdinalIgnoreCase) && line.Length > 2)
                        {
                            // If we already have options, we shouldn't append to question text
                            if (lastOptionIndex == 0)
                            {
                                currentQuestion.QuestionText += " " + line;
                            }
                            else
                            {
                                // Append to the last option text
                                if (lastOptionIndex == 1) currentQuestion.Option1 += " " + line;
                                else if (lastOptionIndex == 2) currentQuestion.Option2 += " " + line;
                                else if (lastOptionIndex == 3) currentQuestion.Option3 += " " + line;
                                else if (lastOptionIndex == 4) currentQuestion.Option4 += " " + line;
                            }
                        }
                    }
                }
            }

            // Save the last question
            if (currentQuestion != null)
            {
                CleanUpQuestion(currentQuestion);
                questions.Add(currentQuestion);
            }

            return questions;
        }

        private void CleanUpQuestion(QuestionVM question)
        {
            question.QuestionText = CleanString(question.QuestionText);
            question.Option1 = CleanString(question.Option1);
            question.Option2 = CleanString(question.Option2);
            question.Option3 = CleanString(question.Option3);
            question.Option4 = CleanString(question.Option4);
        }

        private string? CleanString(string? input)
        {
            if (string.IsNullOrEmpty(input)) return null;
            // Remove excessive whitespace
            return Regex.Replace(input.Trim(), @"\s+", " ");
        }

        private bool IsHeaderFooterOrMetadata(string line)
        {
            var lower = line.ToLowerInvariant();
            return lower.Contains("subject:") ||
                   lower.Contains("course:") ||
                   lower.Contains("semester:") ||
                   lower.Contains("duration:") ||
                   lower.Contains("marks:") ||
                   lower.Contains("date:") ||
                   lower.Contains("generated automatically") ||
                   lower.Contains("department of") ||
                   Regex.IsMatch(lower, @"^page\s*\d+(\s*of\s*\d+)?$") ||
                   Regex.IsMatch(lower, @"^\s*qp_\d+_\d+_[a-f0-9]+\.pdf\s*$");
        }
    }
}
