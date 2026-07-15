using System.ComponentModel.DataAnnotations;

namespace StudentInformationSys.Models
{
    public class Gender
    {
        public int Id { get; set; }

        [Required, StringLength(50)]
        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public ICollection<Student> Students { get; set; } = new List<Student>();
        public ICollection<FacultyMember> FacultyMembers { get; set; } = new List<FacultyMember>();
    }
}
