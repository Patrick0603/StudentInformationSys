using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models.ViewModels
{
    public class VerifyOtpViewModel
    {
        public string UserId { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "OTP")]
        [StringLength(6)]
        public string OTP { get; set; } = string.Empty;
    }
}