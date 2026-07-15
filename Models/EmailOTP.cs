using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class EmailOTP
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(6)]
        public string OTP { get; set; } = string.Empty;

        public DateTime ExpiryTime { get; set; }

        public bool IsUsed { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}