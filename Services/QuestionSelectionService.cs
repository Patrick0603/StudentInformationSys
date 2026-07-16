using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
            var query = _context.Questions
                .Include(q => q.QuestionBank)
                .Where(q => q.IsActive 
                            && q.QuestionBank!.SubjectId == subjectId);

            if (excludedQuestionIds != null && excludedQuestionIds.Any())
            {
                query = query.Where(q => !excludedQuestionIds.Contains(q.QuestionId));
            }

            if (!string.Equals(sectionRule.QuestionType, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(q => q.QuestionType == sectionRule.QuestionType);
            }

            // Syllabus Unit filter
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

                if (allowedUnitIds.Any())
                {
                    query = query.Where(q => q.SyllabusUnitId.HasValue && allowedUnitIds.Contains(q.SyllabusUnitId.Value));
                }
            }

            var matchingQuestions = await query.ToListAsync();

            // BT Levels filter
            if (!string.IsNullOrWhiteSpace(sectionRule.BTLevelDistribution))
            {
                var allowedBTs = sectionRule.BTLevelDistribution
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(b => b.Trim().ToLower())
                    .ToList();

                if (allowedBTs.Any())
                {
                    matchingQuestions = matchingQuestions
                        .Where(q => q.BTLevel != null && allowedBTs.Contains(q.BTLevel.Trim().ToLower()))
                        .ToList();
                }
            }

            // Difficulty filter
            if (!string.IsNullOrWhiteSpace(sectionRule.DifficultyDistribution))
            {
                if (sectionRule.DifficultyDistribution.Contains(":"))
                {
                    var allowedDiffs = sectionRule.DifficultyDistribution
                        .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(part => part.Split(':')[0].Trim().ToLower())
                        .ToList();
                    
                    for (int i = 0; i < allowedDiffs.Count; i++)
                    {
                        if (allowedDiffs[i] == "med") allowedDiffs[i] = "medium";
                    }

                    matchingQuestions = matchingQuestions
                        .Where(q => q.Difficulty != null && allowedDiffs.Contains(q.Difficulty.Trim().ToLower()))
                        .ToList();
                }
                else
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
            }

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
