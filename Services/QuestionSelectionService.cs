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

        public async Task<List<Question>> SelectQuestionsForSectionAsync(
            int subjectId,
            int semesterId,
            PaperPatternSection sectionRule,
            List<int> alreadySelectedQuestionIds)
        {
            // 1. Query matching active questions
            var query = _context.Questions
                .Include(q => q.QuestionBank)
                .Where(q => q.IsActive 
                            && q.QuestionBank!.SubjectId == subjectId);

            if (alreadySelectedQuestionIds != null && alreadySelectedQuestionIds.Any())
            {
                query = query.Where(q => !alreadySelectedQuestionIds.Contains(q.QuestionId));
            }

            if (!string.Equals(sectionRule.QuestionType, "All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(q => q.QuestionType == sectionRule.QuestionType);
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

            // 2. Randomization
            var randomizedCandidates = _randomizationService.Shuffle(matchingQuestions);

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
