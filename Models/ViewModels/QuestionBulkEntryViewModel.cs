using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models.ViewModels
{
    public class QuestionBulkEntryViewModel
    {
        [Required]
        public int QuestionBankId { get; set; }

        public List<QuestionVM> Questions { get; set; } = new();
    }
}
