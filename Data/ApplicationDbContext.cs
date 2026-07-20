using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Models;

namespace StudentInformationSys.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Gender> Genders { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Semester> Semesters { get; set; }
        public DbSet<AcademicYear> AcademicYears { get; set; }
        public DbSet<College> Colleges { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<FacultyMember> FacultyMembers { get; set; }
        public DbSet<Subject> Subjects { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<EmailOTP> EmailOTPs { get; set; }
        public DbSet<QuestionBankHeader> QuestionBankHeaders { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<SyllabusUnit> SyllabusUnits { get; set; }
        public DbSet<PaperPattern> PaperPatterns { get; set; }
        public DbSet<PaperPatternSection> PaperPatternSections { get; set; }
        public DbSet<GeneratedPaper> GeneratedPapers { get; set; }
        public DbSet<GeneratedPaperQuestion> GeneratedPaperQuestions { get; set; }
        public DbSet<QuestionPaperTemplate> QuestionPaperTemplates { get; set; }
        public DbSet<ApiClient> ApiClients { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApiClient>()
                .HasIndex(a => a.ApiKeyHash)
                .IsUnique();


            // College -> Departments
            builder.Entity<Department>()
                .HasOne(d => d.College)
                .WithMany(c => c.Departments)
                .HasForeignKey(d => d.CollegeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Department -> Courses
            builder.Entity<Course>()
                .HasOne(c => c.Department)
                .WithMany(d => d.Courses)
                .HasForeignKey(c => c.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Course -> Branches
            builder.Entity<Branch>()
                .HasOne(b => b.Course)
                .WithMany(c => c.Branches)
                .HasForeignKey(b => b.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            // FacultyMember -> Department
            builder.Entity<FacultyMember>()
                .HasOne(f => f.Department)
                .WithMany(d => d.FacultyMembers)
                .HasForeignKey(f => f.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // FacultyMember -> College
            builder.Entity<FacultyMember>()
                .HasOne(f => f.College)
                .WithMany()
                .HasForeignKey(f => f.CollegeId)
                .OnDelete(DeleteBehavior.Restrict);

            // FacultyMember -> Course
            builder.Entity<FacultyMember>()
                .HasOne(f => f.Course)
                .WithMany()
                .HasForeignKey(f => f.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            // FacultyMember -> Gender
            builder.Entity<FacultyMember>()
                .HasOne(f => f.Gender)
                .WithMany(g => g.FacultyMembers)
                .HasForeignKey(f => f.GenderId)
                .OnDelete(DeleteBehavior.SetNull);

            // FacultyMember -> User
            builder.Entity<FacultyMember>()
                .HasOne(f => f.User)
                .WithMany()
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FacultyMember>().HasIndex(f => f.UserId).IsUnique();
            builder.Entity<Student>().HasIndex(s => s.UserId).IsUnique();
            builder.Entity<College>().HasIndex(c => c.Code).IsUnique();
            builder.Entity<Department>().HasIndex(d => new { d.CollegeId, d.Code }).IsUnique();
            builder.Entity<Course>().HasIndex(c => new { c.DepartmentId, c.Code }).IsUnique();
            builder.Entity<Branch>().HasIndex(b => new { b.CourseId, b.Code }).IsUnique();
            builder.Entity<Subject>().HasIndex(s => new { s.CourseId, s.Code }).IsUnique();
            builder.Entity<FacultyMember>().HasIndex(f => f.EmployeeCode).IsUnique();
            builder.Entity<Student>().HasIndex(s => s.RollNumber).IsUnique();
            builder.Entity<Student>().HasIndex(s => s.EnrollmentNumber).IsUnique();

            // Subject -> Course
            builder.Entity<Subject>()
                .HasOne(s => s.Course)
                .WithMany(c => c.Subjects)
                .HasForeignKey(s => s.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            // Subject -> Branch
            builder.Entity<Subject>()
                .HasOne(s => s.Branch)
                .WithMany(b => b.Subjects)
                .HasForeignKey(s => s.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            // Subject -> Semester
            builder.Entity<Subject>()
                .HasOne(s => s.Semester)
                .WithMany(sem => sem.Subjects)
                .HasForeignKey(s => s.SemesterId)
                .OnDelete(DeleteBehavior.Restrict);

            // Subject -> Department
            builder.Entity<Subject>()
                .HasOne(s => s.Department)
                .WithMany(d => d.Subjects)
                .HasForeignKey(s => s.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Subject -> FacultyMember
            builder.Entity<Subject>()
                .HasOne(s => s.FacultyMember)
                .WithMany(f => f.Subjects)
                .HasForeignKey(s => s.FacultyMemberId)
                .OnDelete(DeleteBehavior.SetNull);

            // Student -> Branch
            builder.Entity<Student>()
                .HasOne(s => s.Branch)
                .WithMany(b => b.Students)
                .HasForeignKey(s => s.BranchId)
                .OnDelete(DeleteBehavior.SetNull);

            // Student -> Gender
            builder.Entity<Student>()
                .HasOne(s => s.Gender)
                .WithMany(g => g.Students)
                .HasForeignKey(s => s.GenderId)
                .OnDelete(DeleteBehavior.SetNull);

            // Student -> Category
            builder.Entity<Student>()
                .HasOne(s => s.Category)
                .WithMany(c => c.Students)
                .HasForeignKey(s => s.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);

            // Student -> Course
            builder.Entity<Student>()
                .HasOne(s => s.Course)
                .WithMany(c => c.Students)
                .HasForeignKey(s => s.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            // Student -> Semester
            builder.Entity<Student>()
                .HasOne(s => s.Semester)
                .WithMany(sem => sem.Students)
                .HasForeignKey(s => s.SemesterId)
                .OnDelete(DeleteBehavior.SetNull);

            // Student -> AcademicYear
            builder.Entity<Student>()
                .HasOne(s => s.AcademicYear)
                .WithMany(a => a.Students)
                .HasForeignKey(s => s.AcademicYearId)
                .OnDelete(DeleteBehavior.SetNull);

            // Student -> User
            builder.Entity<Student>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // QuestionBankHeader -> Subject
            builder.Entity<QuestionBankHeader>()
                .HasOne(q => q.Subject)
                .WithMany()
                .HasForeignKey(q => q.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            // QuestionBankHeader -> Semester
            builder.Entity<QuestionBankHeader>()
                .HasOne(q => q.Semester)
                .WithMany()
                .HasForeignKey(q => q.SemesterId)
                .OnDelete(DeleteBehavior.Restrict);

            // QuestionBankHeader -> AcademicYear
            builder.Entity<QuestionBankHeader>()
                .HasOne(q => q.AcademicYear)
                .WithMany()
                .HasForeignKey(q => q.AcademicYearId)
                .OnDelete(DeleteBehavior.Restrict);

            // QuestionBankHeader -> ApplicationUser
            builder.Entity<QuestionBankHeader>()
                .HasOne(q => q.CreatedBy)
                .WithMany()
                .HasForeignKey(q => q.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Question -> QuestionBankHeader
            builder.Entity<Question>()
                .HasOne(q => q.QuestionBank)
                .WithMany(qb => qb.Questions)
                .HasForeignKey(q => q.QuestionBankId)
                .OnDelete(DeleteBehavior.Cascade);

            // Question -> ApplicationUser
            builder.Entity<Question>()
                .HasOne(q => q.CreatedBy)
                .WithMany()
                .HasForeignKey(q => q.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            // SyllabusUnit configurations and relationships
            builder.Entity<SyllabusUnit>().HasIndex(su => new { su.SubjectId, su.UnitNumber }).IsUnique();
            builder.Entity<SyllabusUnit>().HasIndex(su => new { su.SubjectId, su.Title }).IsUnique();

            builder.Entity<SyllabusUnit>()
                .HasOne(su => su.Subject)
                .WithMany(s => s.SyllabusUnits)
                .HasForeignKey(su => su.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);

            // Question -> SyllabusUnit
            builder.Entity<Question>()
                .HasOne(q => q.SyllabusUnit)
                .WithMany()
                .HasForeignKey(q => q.SyllabusUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            // PaperPattern relationships
            builder.Entity<PaperPattern>()
                .HasOne(p => p.Department)
                .WithMany()
                .HasForeignKey(p => p.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PaperPattern>()
                .HasOne(p => p.Course)
                .WithMany()
                .HasForeignKey(p => p.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PaperPattern>()
                .HasOne(p => p.Subject)
                .WithMany()
                .HasForeignKey(p => p.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PaperPattern>()
                .HasOne(p => p.Semester)
                .WithMany()
                .HasForeignKey(p => p.SemesterId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PaperPattern>()
                .HasOne(p => p.CreatedBy)
                .WithMany()
                .HasForeignKey(p => p.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            // PaperPatternSection cascade delete
            builder.Entity<PaperPatternSection>()
                .HasOne(ps => ps.PaperPattern)
                .WithMany(p => p.Sections)
                .HasForeignKey(ps => ps.PaperPatternId)
                .OnDelete(DeleteBehavior.Cascade);

            // GeneratedPaper relationships
            builder.Entity<GeneratedPaper>()
                .HasOne(gp => gp.Pattern)
                .WithMany()
                .HasForeignKey(gp => gp.PatternId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<GeneratedPaper>()
                .HasOne(gp => gp.Subject)
                .WithMany()
                .HasForeignKey(gp => gp.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<GeneratedPaper>()
                .HasOne(gp => gp.Semester)
                .WithMany()
                .HasForeignKey(gp => gp.SemesterId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<GeneratedPaper>()
                .HasOne(gp => gp.AcademicYear)
                .WithMany()
                .HasForeignKey(gp => gp.AcademicYearId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<GeneratedPaper>()
                .HasOne(gp => gp.GeneratedBy)
                .WithMany()
                .HasForeignKey(gp => gp.GeneratedById)
                .OnDelete(DeleteBehavior.Restrict);

            // GeneratedPaperQuestion composite key and relationships
            builder.Entity<GeneratedPaperQuestion>()
                .HasKey(gq => new { gq.GeneratedPaperId, gq.QuestionId });

            builder.Entity<GeneratedPaperQuestion>()
                .HasOne(gq => gq.GeneratedPaper)
                .WithMany(gp => gp.Questions)
                .HasForeignKey(gq => gq.GeneratedPaperId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<GeneratedPaperQuestion>()
                .HasOne(gq => gq.Question)
                .WithMany()
                .HasForeignKey(gq => gq.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<QuestionPaperTemplate>()
                .HasIndex(qt => qt.CollegeId)
                .IsUnique();

            builder.Entity<QuestionPaperTemplate>()
                .HasOne(qt => qt.College)
                .WithMany()
                .HasForeignKey(qt => qt.CollegeId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
