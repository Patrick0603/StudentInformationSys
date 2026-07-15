namespace StudentInformationSys.Models.ViewModels
{
    public class DashboardViewModel
    {
        // ── Core counts ──────────────────────────────────────────
        public int TotalStudents    { get; set; }
        public int TotalFaculty     { get; set; }
        public int TotalCourses     { get; set; }
        public int TotalSubjects    { get; set; }
        public int TotalDepartments { get; set; }
        public int TotalColleges    { get; set; }
        public int TotalAcademicYears { get; set; }
        public int TotalSemesters   { get; set; }
        public int TotalUsers       { get; set; }

        // ── KPI: active vs inactive ───────────────────────────────
        public int ActiveStudents   { get; set; }
        public int InactiveStudents { get; set; }
        public int ActiveFaculty    { get; set; }
        public int InactiveFaculty  { get; set; }
        public int ActiveCourses    { get; set; }
        public int ActiveSubjects   { get; set; }

        // ── KPI: user role breakdown ──────────────────────────────
        public int TotalAdmins      { get; set; }
        public int TotalFacultyUsers { get; set; }
        public int TotalStudentUsers { get; set; }
        public int ActiveUsers      { get; set; }
        public int InactiveUsers    { get; set; }

        // ── Recent users (for active users table) ─────────────────
        public IList<RecentUserRow> RecentUsers { get; set; } = new List<RecentUserRow>();

        // ── Faculty-specific ──────────────────────────────────────
        public FacultyMember? FacultyProfile   { get; set; }
        public IList<Subject> AssignedSubjects { get; set; } = new List<Subject>();

        // ── Student-specific ──────────────────────────────────────
        public Student? StudentProfile         { get; set; }
        public IList<Subject> EnrolledSubjects { get; set; } = new List<Subject>();
    }

    public class RecentUserRow
    {
        public string FullName  { get; set; } = string.Empty;
        public string Email     { get; set; } = string.Empty;
        public string Role      { get; set; } = string.Empty;
        public bool   IsActive  { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
