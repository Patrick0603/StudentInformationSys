using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using StudentInformationSys.Models;

namespace StudentInformationSys.Services
{
    public class SemanticAnalysisService
    {
        private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "what", "is", "explain", "describe", "define", "discuss", "the", "a", "an", "and", "or", "of", "to", "in", 
            "for", "with", "on", "at", "by", "from", "about", "how", "why", "write", "note", "briefly", "short", "details",
            "give", "list", "state", "enumerate", "compare", "contrast", "differentiate"
        };

        public Task<List<int>> FilterDuplicatesAsync(List<Question> candidates, int requiredCount)
        {
            if (candidates == null || !candidates.Any())
            {
                return Task.FromResult(new List<int>());
            }

            var selected = new List<Question>();

            foreach (var candidate in candidates)
            {
                bool isDuplicate = false;
                foreach (var s in selected)
                {
                    double sim = GetCosineSimilarity(candidate.QuestionText, s.QuestionText);
                    if (sim > 0.55) // 55% similarity threshold
                    {
                        isDuplicate = true;
                        break;
                    }
                }

                if (!isDuplicate)
                {
                    selected.Add(candidate);
                }

                if (selected.Count == requiredCount)
                {
                    break;
                }
            }

            return Task.FromResult(selected.Select(q => q.QuestionId).ToList());
        }

        private double GetCosineSimilarity(string text1, string text2)
        {
            var words1 = GetWordFrequency(text1);
            var words2 = GetWordFrequency(text2);

            var allWords = words1.Keys.Union(words2.Keys).ToList();

            double dotProduct = 0;
            double mag1 = 0;
            double mag2 = 0;

            foreach (var word in allWords)
            {
                double val1 = words1.TryGetValue(word, out var v1) ? v1 : 0;
                double val2 = words2.TryGetValue(word, out var v2) ? v2 : 0;

                dotProduct += val1 * val2;
                mag1 += val1 * val1;
                mag2 += val2 * val2;
            }

            if (mag1 == 0 || mag2 == 0) return 0;

            return dotProduct / (Math.Sqrt(mag1) * Math.Sqrt(mag2));
        }

        private Dictionary<string, int> GetWordFrequency(string text)
        {
            var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(text)) return result;

            var cleanText = Regex.Replace(text.ToLower(), @"[^\w\s]", "");
            var tokens = cleanText.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var token in tokens)
            {
                if (token.Length <= 2 || StopWords.Contains(token))
                {
                    continue;
                }

                if (result.ContainsKey(token))
                {
                    result[token]++;
                }
                else
                {
                    result[token] = 1;
                }
            }

            return result;
        }
    }
}
