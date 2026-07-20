using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class ApiClient
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string ClientName { get; set; } = string.Empty;

        [Required, StringLength(128)]
        public string ApiKeyHash { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public string? AllowedOrigins { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
