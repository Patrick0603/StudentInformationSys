using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;

namespace StudentInformationSys.Services
{
    public class QuestionSelectionService
    {
        private readonly ApplicationDbContext _context;
        private readonly RandomizationService _randomizationService;
        private readonly SemanticAnalysisService _semanticAnalysisService;

        public QuestionSelectionService(
            ApplicationDbContext context,
            RandomizationService randomizationService,
            SemanticAnalysisService semanticAnalysisService)
        {
            _context = context;
            _randomizationService = randomizationService;
            _semanticAnalysisService = semanticAnalysisService;
        }

        public async Task<List<Question>> GetMatchingCandidatesAsync(
            int subjectId,
            PaperPatternSection sectionRule,
            List<int> excludedQuestionIds)
        {
            string? difficultiesString = null;
            if (!string.IsNullOrWhiteSpace(sectionRule.DifficultyDistribution))
            {
                if (sectionRule.DifficultyDistribution.Contains(":"))
                {
                    var allowedDiffs = sectionRule.DifficultyDistribution
                        .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(part => part.Split(':')[0].Trim().ToLower())
                        .Select(d => d == "med" ? "medium" : d)
                        .ToList();
                    difficultiesString = string.Join(",", allowedDiffs);
                }
                else
                {
                    var allowedDiffs = sectionRule.DifficultyDistribution
                        .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(d => d.Trim().ToLower())
                        .ToList();
                    difficultiesString = string.Join(",", allowedDiffs);
                }
            }

            string? excludedString = null;
            if (excludedQuestionIds != null && excludedQuestionIds.Any())
            {
                excludedString = string.Join(",", excludedQuestionIds);
            }

            string? btLevelsString = null;
            if (!string.IsNullOrWhiteSpace(sectionRule.BTLevelDistribution))
            {
                var allowedBTs = sectionRule.BTLevelDistribution
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(b => b.Trim().ToLower())
                    .ToList();
                btLevelsString = string.Join(",", allowedBTs);
            }

            string? syllabusUnitIdsString = null;
            if (!string.IsNullOrWhiteSpace(sectionRule.SyllabusUnitIds))
            {
                var allowedUnitIds = sectionRule.SyllabusUnitIds
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(id => {
                        int.TryParse(id.Trim(), out int val);
                        return val;
                    })
                    .Where(val => val > 0)
                    .ToList();
                syllabusUnitIdsString = string.Join(",", allowedUnitIds);
            }

            var subjectIdParam = new SqlParameter("@SubjectId", subjectId);
            var questionTypeParam = new SqlParameter("@QuestionType", sectionRule.QuestionType ?? "All");
            var syllabusUnitIdsParam = new SqlParameter("@SyllabusUnitIds", syllabusUnitIdsString ?? (object)DBNull.Value);
            var btLevelsParam = new SqlParameter("@BTLevels", btLevelsString ?? (object)DBNull.Value);
            var difficultiesParam = new SqlParameter("@Difficulties", difficultiesString ?? (object)DBNull.Value);
            var excludedParam = new SqlParameter("@ExcludedQuestionIds", excludedString ?? (object)DBNull.Value);

            var matchingQuestions = await _context.Questions
                .FromSqlRaw("EXEC sp_GetMatchingQuestions @SubjectId, @QuestionType, @SyllabusUnitIds, @BTLevels, @Difficulties, @ExcludedQuestionIds",
                    subjectIdParam, questionTypeParam, syllabusUnitIdsParam, btLevelsParam, difficultiesParam, excludedParam)
                .Include(q => q.QuestionBank)
                .ToListAsync();

            return matchingQuestions;
        }

        public async Task<List<Question>> SelectQuestionsForSectionAsync(
            int subjectId,
            int semesterId,
            PaperPatternSection sectionRule,
            List<int> alreadySelectedQuestionIds)
        {
            // 1. Query matching active questions via centralized helper
            var matchingQuestions = await GetMatchingCandidatesAsync(subjectId, sectionRule, alreadySelectedQuestionIds);

            // 2. Randomization & Difficulty Filtering
            List<Question> randomizedCandidates;

            if (!string.IsNullOrWhiteSpace(sectionRule.DifficultyDistribution) && sectionRule.DifficultyDistribution.Contains(":"))
            {
                // Percentage-based distribution format: "Easy:40,Medium:40,Hard:20"
                var parts = sectionRule.DifficultyDistribution
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Trim())
                    .ToList();

                int easyPct = 0, medPct = 0, hardPct = 0;
                foreach (var part in parts)
                {
                    var kv = part.Split(':');
                    if (kv.Length == 2)
                    {
                        var key = kv[0].Trim().ToLower();
                        int.TryParse(kv[1], out int val);
                        if (key == "easy") easyPct = val;
                        else if (key == "medium" || key == "med") medPct = val;
                        else if (key == "hard") hardPct = val;
                    }
                }

                // Calculate target question counts for each difficulty
                int totalTarget = sectionRule.QuestionCount;
                int easyTarget = (int)Math.Round(totalTarget * (easyPct / 100.0));
                int medTarget = (int)Math.Round(totalTarget * (medPct / 100.0));
                int hardTarget = totalTarget - easyTarget - medTarget; // ensure sum equals totalTarget

                // Group available matching questions by difficulty
                var easyCandidates = matchingQuestions.Where(q => string.Equals(q.Difficulty, "Easy", StringComparison.OrdinalIgnoreCase)).ToList();
                var medCandidates = matchingQuestions.Where(q => string.Equals(q.Difficulty, "Medium", StringComparison.OrdinalIgnoreCase)).ToList();
                var hardCandidates = matchingQuestions.Where(q => string.Equals(q.Difficulty, "Hard", StringComparison.OrdinalIgnoreCase)).ToList();

                // Shuffle each candidate pool
                var shuffledEasy = _randomizationService.Shuffle(easyCandidates);
                var shuffledMed = _randomizationService.Shuffle(medCandidates);
                var shuffledHard = _randomizationService.Shuffle(hardCandidates);

                // Build prioritized candidates list:
                // Primary list (up to target for each difficulty)
                var primaryList = new List<Question>();
                primaryList.AddRange(shuffledEasy.Take(easyTarget));
                primaryList.AddRange(shuffledMed.Take(medTarget));
                primaryList.AddRange(shuffledHard.Take(hardTarget));

                // Secondary list (all remaining questions shuffled together as fallbacks)
                var remainingEasy = shuffledEasy.Skip(easyTarget);
                var remainingMed = shuffledMed.Skip(medTarget);
                var remainingHard = shuffledHard.Skip(hardTarget);
                
                var remainingAll = remainingEasy.Concat(remainingMed).Concat(remainingHard).ToList();
                var shuffledRemaining = _randomizationService.Shuffle(remainingAll);

                // Combined candidates (maintains priority order where the target proportional selection is processed first)
                randomizedCandidates = primaryList.Concat(shuffledRemaining).ToList();
            }
            else
            {
                // Old compatibility filter (simple list format: "Easy,Medium")
                if (!string.IsNullOrWhiteSpace(sectionRule.DifficultyDistribution))
                {
                    var allowedDiffs = sectionRule.DifficultyDistribution
                        .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(d => d.Trim().ToLower())
                        .ToList();

                    if (allowedDiffs.Any())
                    {
                        matchingQuestions = matchingQuestions
                            .Where(q => q.Difficulty != null && allowedDiffs.Contains(q.Difficulty.Trim().ToLower()))
                            .ToList();
                    }
                }

                if (!matchingQuestions.Any())
                {
                    return new List<Question>();
                }

                randomizedCandidates = _randomizationService.Shuffle(matchingQuestions);
            }

            // 3. Semantic Analysis duplicate filter
            var selectedIds = await _semanticAnalysisService.FilterDuplicatesAsync(
                randomizedCandidates, 
                sectionRule.QuestionCount);

            // 4. Retrieve ordered select targets
            var result = new List<Question>();
            foreach (var id in selectedIds)
            {
                var q = randomizedCandidates.FirstOrDefault(x => x.QuestionId == id);
                if (q != null)
                {
                    result.Add(q);
                }
            }

            // Fallback
            if (result.Count < sectionRule.QuestionCount && result.Count < randomizedCandidates.Count)
            {
                var remainingCount = sectionRule.QuestionCount - result.Count;
                var unselected = randomizedCandidates
                    .Where(q => !result.Any(r => r.QuestionId == q.QuestionId))
                    .Take(remainingCount);
                result.AddRange(unselected);
            }

            return result;
        }
    }
}
