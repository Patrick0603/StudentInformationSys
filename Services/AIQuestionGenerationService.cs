using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using StudentInformationSys.Models;
using StudentInformationSys.Models.ViewModels;

namespace StudentInformationSys.Services
{
    public class AIQuestionGenerationService
    {
        private readonly HttpClient _httpClient;
        private readonly string? _apiKey;
        private readonly string _model;

        public AIQuestionGenerationService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _apiKey = configuration["Gemini:ApiKey"];
            _model = configuration["Gemini:Model"] ?? "gemini-2.5-flash";
        }

        public async Task<List<GeneratedQuestionItemViewModel>> GenerateQuestionsAsync(
            string contextText, 
            int numQuestions, 
            string questionType, 
            string? topic = null, 
            string? btLevel = null, 
            string? difficulty = null, 
            int? marks = null,
            List<string>? avoidQuestions = null,
            string? syllabusUnitInfo = null,
            bool generateDiagramQuestions = false)
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("Gemini API key is not configured. Please add Gemini:ApiKey to your configuration.");
            }

            var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

            var typePrompt = questionType switch
            {
                "MCQ" => "multiple-choice questions (MCQ)",
                "Text" => "descriptive text questions (Text)",
                _ => "multiple-choice questions (MCQ) and descriptive text questions (Text)"
            };

            var topicConstraint = !string.IsNullOrEmpty(topic) ? $"The questions MUST be focused specifically on the topic: '{topic}'." : "";
            var btConstraint = !string.IsNullOrEmpty(btLevel) ? $"The questions MUST be at Bloom's Taxonomy Level: '{btLevel}'." : "";
            var difficultyConstraint = !string.IsNullOrEmpty(difficulty) ? $"The questions MUST have a difficulty level: '{difficulty}'." : "";
            var unitConstraint = !string.IsNullOrEmpty(syllabusUnitInfo) ? $"The questions MUST be focused specifically on the syllabus unit: '{syllabusUnitInfo}'." : "";
            var avoidPrompt = (avoidQuestions != null && avoidQuestions.Any())
                ? "You MUST NOT generate any questions similar to the following existing questions:\n" + string.Join("\n", avoidQuestions.Select(q => $"- {q}"))
                : "";

            var diagramPrompt = generateDiagramQuestions 
                ? "IMPORTANT: The questions MUST be diagram-based. This means the question text MUST refer to a diagram or visual illustration (e.g., 'In the circuit diagram shown below...', 'Based on the tree structure diagram...', 'Given the flow diagram...'). You MUST also provide a detailed description of what the diagram should show in the 'diagramPrompt' field."
                : "";

            var prompt = $@"
You are an expert academic evaluator. Extract or generate exactly {numQuestions} {typePrompt} from the following source text.
{topicConstraint}
{btConstraint}
{difficultyConstraint}
{unitConstraint}
{avoidPrompt}
{diagramPrompt}

You MUST output a single JSON object with a key named ""questions"" containing an array of question objects.
Do not wrap your JSON in ```json markdown formatting. Output raw JSON.

Each question object must adhere to this JSON format:
{{
  ""questionType"": ""MCQ"" or ""Text"",
  ""unit"": ""Unit name or number"",
  ""btLevel"": ""BT1"", ""BT2"", ""BT3"", ""BT4"", ""BT5"", or ""BT6"" (Bloom's Taxonomy level),
  ""difficulty"": ""Easy"", ""Medium"", or ""Hard"",
  ""questionText"": ""The actual text of the question (must refer to the diagram if diagram-based)"",
  ""option1"": ""Option A content (only for MCQ)"",
  ""option2"": ""Option B content (only for MCQ)"",
  ""option3"": ""Option C content (only for MCQ)"",
  ""option4"": ""Option D content (only for MCQ)"",
  ""correctOption"": integer (1, 2, 3, or 4 for MCQ, null or omitted for Text),
  ""diagramPrompt"": ""Detailed description of what the diagram should show (only if diagram-based, otherwise null)""
}}

Here is the source text to generate questions from:
---
{contextText}
---
";

            return await CallGeminiQuestionsApiAsync(endpoint, prompt);
        }

        public async Task<List<GeneratedQuestionItemViewModel>> GenerateQuestionsByTopicAsync(
            string topic, 
            string btLevel, 
            string difficulty, 
            int numQuestions, 
            string questionType,
            List<string>? avoidQuestions = null,
            string? syllabusUnitInfo = null,
            bool generateDiagramQuestions = false)
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("Gemini API key is not configured. Please add Gemini:ApiKey to your configuration.");
            }

            var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

            var typePrompt = questionType switch
            {
                "MCQ" => "multiple-choice questions (MCQ)",
                "Text" => "descriptive text questions (Text)",
                _ => "multiple-choice questions (MCQ) and descriptive text questions (Text)"
            };

            var unitConstraint = !string.IsNullOrEmpty(syllabusUnitInfo) ? $"The questions MUST be focused specifically on the syllabus unit: '{syllabusUnitInfo}'." : "";
            var avoidPrompt = (avoidQuestions != null && avoidQuestions.Any())
                ? "You MUST NOT generate any questions similar to the following existing questions:\n" + string.Join("\n", avoidQuestions.Select(q => $"- {q}"))
                : "";

            var diagramPrompt = generateDiagramQuestions 
                ? "IMPORTANT: The questions MUST be diagram-based. This means the question text MUST refer to a diagram or visual illustration (e.g., 'In the circuit diagram shown below...', 'Based on the tree structure diagram...', 'Given the flow diagram...'). You MUST also provide a detailed description of what the diagram should show in the 'diagramPrompt' field."
                : "";

            var prompt = $@"
You are an expert academic evaluator. Generate exactly {numQuestions} {typePrompt} on the topic '{topic}' at Bloom's Taxonomy level '{btLevel}', with difficulty '{difficulty}'.
{unitConstraint}
{avoidPrompt}
{diagramPrompt}

You MUST output a single JSON object with a key named ""questions"" containing an array of question objects.
Do not wrap your JSON in ```json markdown formatting. Output raw JSON.

Each question object must adhere to this JSON format:
{{
  ""questionType"": ""MCQ"" or ""Text"",
  ""unit"": ""Unit name or number"",
  ""btLevel"": ""{btLevel}"",
  ""difficulty"": ""{difficulty}"",
  ""questionText"": ""The actual text of the question (must refer to the diagram if diagram-based)"",
  ""option1"": ""Option A content (only for MCQ)"",
  ""option2"": ""Option B content (only for MCQ)"",
  ""option3"": ""Option C content (only for MCQ)"",
  ""option4"": ""Option D content (only for MCQ)"",
  ""correctOption"": integer (1, 2, 3, or 4 for MCQ, null or omitted for Text),
  ""diagramPrompt"": ""Detailed description of what the diagram should show (only if diagram-based, otherwise null)""
}}
";

            return await CallGeminiQuestionsApiAsync(endpoint, prompt);
        }

        public async Task<List<string>> ExtractTopicsFromTextAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("Gemini API key is not configured.");
            }

            var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

            var prompt = $@"
You are an academic parser. Analyze the following text and extract up to 8 key topic names or chapter titles discussed in it.
You MUST output a single JSON object with a key named ""topics"" containing an array of topic strings.
Do not wrap your JSON in ```json markdown formatting. Output raw JSON.

Example output format:
{{
  ""topics"": [""Topic 1"", ""Topic 2""]
}}

Here is the text:
---
{text}
---
";

            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = new
                {
                    responseMimeType = "application/json"
                }
            };

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var jsonPayload = JsonSerializer.Serialize(payload);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(endpoint, content);
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new Exception($"Gemini API request failed with status {response.StatusCode}: {errorContent}");
            }

            var responseString = await response.Content.ReadAsStringAsync();
            using (var jsonDoc = JsonDocument.Parse(responseString))
            {
                var root = jsonDoc.RootElement;
                if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                {
                    throw new Exception("AI returned no candidates.");
                }

                var textPart = candidates[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
                if (string.IsNullOrEmpty(textPart))
                {
                    return new List<string>();
                }

                var rawText = CleanJsonString(textPart);

                var result = JsonSerializer.Deserialize<GeminiTopicsResult>(rawText, options);
                return result?.Topics ?? new List<string>();
            }
        }

        private async Task<List<GeneratedQuestionItemViewModel>> CallGeminiQuestionsApiAsync(string endpoint, string prompt)
        {
            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = new
                {
                    responseMimeType = "application/json"
                }
            };

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var jsonPayload = JsonSerializer.Serialize(payload);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(endpoint, content);
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new Exception($"Gemini API request failed with status {response.StatusCode}: {errorContent}");
            }

            var responseString = await response.Content.ReadAsStringAsync();
            using (var jsonDoc = JsonDocument.Parse(responseString))
            {
                var root = jsonDoc.RootElement;
                if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                {
                    throw new Exception("AI returned no candidates.");
                }

                var textPart = candidates[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
                if (string.IsNullOrEmpty(textPart))
                {
                    throw new Exception("AI returned empty content.");
                }

                var rawText = CleanJsonString(textPart);

                var result = JsonSerializer.Deserialize<GeminiQuestionsResult>(rawText, options);
                return result?.Questions ?? new List<GeneratedQuestionItemViewModel>();
            }
        }

        public async Task<List<int>> FilterDuplicateQuestionsAsync(List<Question> candidates, int requiredCount)
        {
            if (candidates == null || !candidates.Any())
            {
                return new List<int>();
            }

            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new InvalidOperationException("Gemini API key is not configured.");
            }

            var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

            var questionsListString = string.Join("\n", candidates.Select(c => $"ID: {c.QuestionId} | Text: {c.QuestionText}"));

            var prompt = $@"
You are an expert academic evaluator. You are given a list of candidate questions.
Your task is to:
1. Identify any questions that are semantically identical or highly similar (i.e. they test the same concept in a virtually identical way, such as ""Define photosynthesis"" vs ""Explain the process of photosynthesis"").
2. From each group of semantically identical/similar questions, keep only one representative question.
3. From the remaining unique questions, select exactly {requiredCount} questions. If there are not enough unique questions, select as many unique ones as possible.
4. Return the IDs of the selected questions.

Input questions (format: ID: [id] | Text: [text]):
{questionsListString}

You MUST output a single JSON object with a key ""selectedQuestionIds"" containing an array of integer IDs.
Do not wrap your JSON in ```json markdown formatting. Output raw JSON.
";

            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = new
                {
                    responseMimeType = "application/json"
                }
            };

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var jsonPayload = JsonSerializer.Serialize(payload);
            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(endpoint, content);
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new Exception($"Gemini API request failed with status {response.StatusCode}: {errorContent}");
            }

            var responseString = await response.Content.ReadAsStringAsync();
            using (var jsonDoc = JsonDocument.Parse(responseString))
            {
                var root = jsonDoc.RootElement;
                if (!root.TryGetProperty("candidates", out var apiCandidates) || apiCandidates.GetArrayLength() == 0)
                {
                    throw new Exception("AI returned no candidates.");
                }

                var textPart = apiCandidates[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
                if (string.IsNullOrEmpty(textPart))
                {
                    throw new Exception("AI returned empty content.");
                }

                var rawText = CleanJsonString(textPart);

                var result = JsonSerializer.Deserialize<GeminiSelectionResult>(rawText, options);
                return result?.SelectedQuestionIds ?? new List<int>();
            }
        }

        private static string CleanJsonString(string text)
        {
            var rawText = text.Trim();
            if (rawText.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
            {
                rawText = rawText.Substring(7);
            }
            else if (rawText.StartsWith("```", StringComparison.OrdinalIgnoreCase))
            {
                rawText = rawText.Substring(3);
            }

            if (rawText.EndsWith("```", StringComparison.OrdinalIgnoreCase))
            {
                rawText = rawText.Substring(0, rawText.Length - 3);
            }

            rawText = rawText.Trim();

            // Extract only the first complete JSON object
            // Find the first { and matching }
            int firstBrace = rawText.IndexOf('{');
            if (firstBrace == -1) return rawText;

            int braceCount = 0;
            int lastBrace = -1;

            for (int i = firstBrace; i < rawText.Length; i++)
            {
                if (rawText[i] == '{') braceCount++;
                else if (rawText[i] == '}') braceCount--;

                if (braceCount == 0)
                {
                    lastBrace = i;
                    break;
                }
            }

            if (lastBrace > firstBrace)
            {
                rawText = rawText.Substring(firstBrace, lastBrace - firstBrace + 1);
            }

            return rawText.Trim();
        }

        private class GeminiSelectionResult
        {
            [JsonPropertyName("selectedQuestionIds")]
            public List<int> SelectedQuestionIds { get; set; } = new();
        }

        private class GeminiQuestionsResult
        {
            [JsonPropertyName("questions")]
            public List<GeneratedQuestionItemViewModel> Questions { get; set; } = new();
        }

        private class GeminiTopicsResult
        {
            [JsonPropertyName("topics")]
            public List<string> Topics { get; set; } = new();
        }
    }
}
