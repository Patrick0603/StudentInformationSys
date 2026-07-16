using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class QuestionPaperTemplate
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int CollegeId { get; set; }
        public College? College { get; set; }

        [Required, StringLength(200)]
        public string CollegeDisplayName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? LogoPath { get; set; }

        [StringLength(500)]
        public string? HeaderLeftText { get; set; }

        [StringLength(500)]
        public string? HeaderRightText { get; set; }

        [StringLength(500)]
        public string? FooterText { get; set; }

        [Required, StringLength(20)]
        public string LogoPosition { get; set; } = "Center"; // Left, Center, Right

        public int LogoWidth { get; set; } = 60;

        public int LogoHeight { get; set; } = 60;

        [Required, StringLength(20)]
        public string TextAlignment { get; set; } = "Center"; // Left, Center, Right

        public int HeaderFontSize { get; set; } = 14;

        public int BodyFontSize { get; set; } = 11;

        public double SpacingMultiplier { get; set; } = 1.0;

        [Required, StringLength(20)]
        public string DividerStyle { get; set; } = "Solid"; // Solid, Dotted, None

        public bool ShowMetadataLabels { get; set; } = true;

        public bool ShowPageNumbers { get; set; } = true;

        public string? Instructions { get; set; }
    }
}
