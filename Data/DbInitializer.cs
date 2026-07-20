using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Models;

namespace StudentInformationSys.Data
{
    public static class DbInitializer
    {
        public static readonly string[] Roles =
        {
            "SuperAdmin", "Admin", "Faculty", "Student"
        };

        public static async Task SeedRolesAndSuperAdminAsync(
            ApplicationDbContext context,
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager)
        {
            // Seed roles
            foreach (var role in Roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // Seed super admin
            const string superAdminEmail = "superadmin@sis.com";
            const string superAdminPassword = "SuperAdmin@123";

            var superAdmin = await userManager.FindByEmailAsync(superAdminEmail);
            if (superAdmin == null)
            {
                superAdmin = new ApplicationUser
                {
                    UserName = superAdminEmail,
                    Email = superAdminEmail,
                    FirstName = "Super",
                    LastName = "Admin",
                    EmailConfirmed = true,
                    IsActive = true
                };
                var result = await userManager.CreateAsync(superAdmin, superAdminPassword);
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(superAdmin, "SuperAdmin");
            }

            // Seed default test API Client for third-party API testing
            if (!await context.ApiClients.AnyAsync())
            {
                context.ApiClients.Add(new ApiClient
                {
                    ClientName = "Test Third-Party Client",
                    ApiKeyHash = StudentInformationSys.Authentication.ApiKeyAuthenticationHandler.HashApiKey("TEST-API-KEY-12345"),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
                await context.SaveChangesAsync();
            }



            var college = await context.Colleges.FirstOrDefaultAsync(c => c.Code == "COEP");
            if (college == null)
            {
                college = new College
                {
                    Name = "COEP Technological University",
                    Code = "COEP",
                    Email = "admin@coep.edu",
                    IsActive = true
                };
                context.Colleges.Add(college);
                await context.SaveChangesAsync();
            }

            // Seed Departments (Faculties)
            var cseDept = await context.Departments.FirstOrDefaultAsync(d => d.Code == "CSE" && d.CollegeId == college.Id);
            if (cseDept == null)
            {
                cseDept = new Department { Name = "Computer Science and Engineering", Code = "CSE", CollegeId = college.Id, IsActive = true };
                context.Departments.Add(cseDept);
            }
            var entcDept = await context.Departments.FirstOrDefaultAsync(d => d.Code == "ENTC" && d.CollegeId == college.Id);
            if (entcDept == null)
            {
                entcDept = new Department { Name = "Electronics and Telecommunication", Code = "ENTC", CollegeId = college.Id, IsActive = true };
                context.Departments.Add(entcDept);
            }
            var mechDept = await context.Departments.FirstOrDefaultAsync(d => d.Code == "MECH" && d.CollegeId == college.Id);
            if (mechDept == null)
            {
                mechDept = new Department { Name = "Mechanical Engineering", Code = "MECH", CollegeId = college.Id, IsActive = true };
                context.Departments.Add(mechDept);
            }
            await context.SaveChangesAsync();

            // Seed Courses
            var btechCse = await context.Courses.FirstOrDefaultAsync(c => c.Code == "BTECH-CSE" && c.DepartmentId == cseDept.Id);
            if (btechCse == null)
            {
                btechCse = new Course { Name = "B.Tech Computer Science", Code = "BTECH-CSE", DepartmentId = cseDept.Id, DurationYears = 4, IsActive = true };
                context.Courses.Add(btechCse);
            }
            var mtechSe = await context.Courses.FirstOrDefaultAsync(c => c.Code == "MTECH-SE" && c.DepartmentId == cseDept.Id);
            if (mtechSe == null)
            {
                mtechSe = new Course { Name = "M.Tech Software Engineering", Code = "MTECH-SE", DepartmentId = cseDept.Id, DurationYears = 2, IsActive = true };
                context.Courses.Add(mtechSe);
            }

            var btechEntc = await context.Courses.FirstOrDefaultAsync(c => c.Code == "BTECH-ENTC" && c.DepartmentId == entcDept.Id);
            if (btechEntc == null)
            {
                btechEntc = new Course { Name = "B.Tech Electronics & Telecommunication", Code = "BTECH-ENTC", DepartmentId = entcDept.Id, DurationYears = 4, IsActive = true };
                context.Courses.Add(btechEntc);
            }
            var mtechVlsi = await context.Courses.FirstOrDefaultAsync(c => c.Code == "MTECH-VLSI" && c.DepartmentId == entcDept.Id);
            if (mtechVlsi == null)
            {
                mtechVlsi = new Course { Name = "M.Tech VLSI & Embedded Systems", Code = "MTECH-VLSI", DepartmentId = entcDept.Id, DurationYears = 2, IsActive = true };
                context.Courses.Add(mtechVlsi);
            }

            var btechMech = await context.Courses.FirstOrDefaultAsync(c => c.Code == "BTECH-MECH" && c.DepartmentId == mechDept.Id);
            if (btechMech == null)
            {
                btechMech = new Course { Name = "B.Tech Mechanical Engineering", Code = "BTECH-MECH", DepartmentId = mechDept.Id, DurationYears = 4, IsActive = true };
                context.Courses.Add(btechMech);
            }
            await context.SaveChangesAsync();

            // Seed Branches
            var branchCse = await context.Branches.FirstOrDefaultAsync(b => b.Code == "CSE" && b.CourseId == btechCse.Id);
            if (branchCse == null)
            {
                branchCse = new Branch { Name = "Computer Science", Code = "CSE", CourseId = btechCse.Id, IsActive = true };
                context.Branches.Add(branchCse);
            }
            var branchSe = await context.Branches.FirstOrDefaultAsync(b => b.Code == "SE" && b.CourseId == mtechSe.Id);
            if (branchSe == null)
            {
                branchSe = new Branch { Name = "Software Engineering", Code = "SE", CourseId = mtechSe.Id, IsActive = true };
                context.Branches.Add(branchSe);
            }
            var branchEntc = await context.Branches.FirstOrDefaultAsync(b => b.Code == "ENTC" && b.CourseId == btechEntc.Id);
            if (branchEntc == null)
            {
                branchEntc = new Branch { Name = "Electronics & Telecommunication", Code = "ENTC", CourseId = btechEntc.Id, IsActive = true };
                context.Branches.Add(branchEntc);
            }
            var branchVlsi = await context.Branches.FirstOrDefaultAsync(b => b.Code == "VLSI" && b.CourseId == mtechVlsi.Id);
            if (branchVlsi == null)
            {
                branchVlsi = new Branch { Name = "VLSI & Embedded Systems", Code = "VLSI", CourseId = mtechVlsi.Id, IsActive = true };
                context.Branches.Add(branchVlsi);
            }
            var branchMech = await context.Branches.FirstOrDefaultAsync(b => b.Code == "MECH" && b.CourseId == btechMech.Id);
            if (branchMech == null)
            {
                branchMech = new Branch { Name = "Mechanical Engineering", Code = "MECH", CourseId = btechMech.Id, IsActive = true };
                context.Branches.Add(branchMech);
            }
            await context.SaveChangesAsync();

            // Define local references for standard student seeding below
            var department = cseDept;
            var course = btechCse;
            var branch = branchCse;

            var semester = await context.Semesters.FirstOrDefaultAsync(s => s.SemesterNumber == 1);
            if (semester == null)
            {
                semester = new Semester
                {
                    Name = "Semester 1",
                    SemesterNumber = 1,
                    IsActive = true
                };
                context.Semesters.Add(semester);
                await context.SaveChangesAsync();
            }

            var academicYear = await context.AcademicYears.FirstOrDefaultAsync(a => a.Name == "2026-2027");
            if (academicYear == null)
            {
                academicYear = new AcademicYear
                {
                    Name = "2026-2027",
                    StartYear = 2026,
                    EndYear = 2027,
                    IsCurrent = true,
                    IsActive = true
                };
                context.AcademicYears.Add(academicYear);
                await context.SaveChangesAsync();
            }

            // Seed Subjects
            var subjectsList = new List<(string Name, string Code, int Credits, int CourseId, int DeptId)>
            {
                // B.Tech CSE
                ("Data Structures & Algorithms", "CS-201", 4, btechCse.Id, cseDept.Id),
                ("Object Oriented Programming", "CS-202", 3, btechCse.Id, cseDept.Id),
                ("Database Management Systems", "CS-301", 4, btechCse.Id, cseDept.Id),
                ("Operating Systems", "CS-302", 3, btechCse.Id, cseDept.Id),
                
                // M.Tech SE
                ("Advanced Software Architecture", "SE-501", 4, mtechSe.Id, cseDept.Id),
                ("Cloud Computing Technologies", "SE-502", 3, mtechSe.Id, cseDept.Id),
                
                // B.Tech ENTC
                ("Analog Communication", "EC-201", 4, btechEntc.Id, entcDept.Id),
                ("Digital Signal Processing", "EC-202", 4, btechEntc.Id, entcDept.Id),
                ("Microprocessors & Microcontrollers", "EC-301", 3, btechEntc.Id, entcDept.Id),
                
                // M.Tech VLSI
                ("VLSI Design", "VL-501", 4, mtechVlsi.Id, entcDept.Id),
                ("Embedded Real-Time Systems", "VL-502", 4, mtechVlsi.Id, entcDept.Id),
                
                // B.Tech MECH
                ("Thermodynamics", "ME-201", 4, btechMech.Id, mechDept.Id),
                ("Fluid Mechanics", "ME-202", 4, btechMech.Id, mechDept.Id),
                ("Theory of Machines", "ME-301", 3, btechMech.Id, mechDept.Id)
            };

            foreach (var s in subjectsList)
            {
                if (!await context.Subjects.AnyAsync(sub => sub.Code == s.Code && sub.CourseId == s.CourseId))
                {
                    context.Subjects.Add(new Subject
                    {
                        Name = s.Name,
                        Code = s.Code,
                        Credits = s.Credits,
                        CourseId = s.CourseId,
                        SemesterId = semester.Id,
                        DepartmentId = s.DeptId,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }
            await context.SaveChangesAsync();

            var male = await context.Genders.FirstOrDefaultAsync(g => g.Name == "Male");
            if (male == null)
            {
                male = new Gender { Name = "Male", IsActive = true };
                context.Genders.Add(male);
                await context.SaveChangesAsync();
            }

            var general = await context.Categories.FirstOrDefaultAsync(c => c.Name == "General");
            if (general == null)
            {
                general = new Category { Name = "General", IsActive = true };
                context.Categories.Add(general);
                await context.SaveChangesAsync();
            }

            var admin = await EnsureUserAsync(userManager, "admin@coep.edu", "Admin@123", "COEP", "Admin", college.Id, "Admin");
            var faculty = await EnsureUserAsync(userManager, "faculty@coep.edu", "Faculty@123", "COEP", "Faculty", college.Id, "Faculty");
            var student = await EnsureUserAsync(userManager, "student@coep.edu", "Student@123", "COEP", "Student", college.Id, "Student");

            if (!await context.FacultyMembers.AnyAsync(f => f.UserId == faculty.Id))
            {
                context.FacultyMembers.Add(new FacultyMember
                {
                    UserId = faculty.Id,
                    FirstName = faculty.FirstName,
                    LastName = faculty.LastName,
                    Email = faculty.Email,
                    EmployeeCode = "COEP-FAC-001",
                    DepartmentId = department.Id,
                    CollegeId = college.Id,
                    GenderId = male.Id,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
            }

            if (!await context.Students.AnyAsync(s => s.UserId == student.Id))
            {
                context.Students.Add(new Student
                {
                    UserId = student.Id,
                    FirstName = student.FirstName,
                    LastName = student.LastName,
                    Email = student.Email,
                    RollNumber = "COEP-STU-001",
                    EnrollmentNumber = "COEP2026001",
                    CourseId = course.Id,
                    BranchId = branch.Id,
                    SemesterId = semester.Id,
                    AcademicYearId = academicYear.Id,
                    GenderId = male.Id,
                    CategoryId = general.Id,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await context.SaveChangesAsync();
            await MigrateLegacyUnitsAsync(context);
        }

        private static async Task<ApplicationUser> EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string password,
            string firstName,
            string lastName,
            int collegeId,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FirstName = firstName,
                    LastName = lastName,
                    CollegeId = collegeId,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded) return user;
            }

            if (!await userManager.IsInRoleAsync(user, role))
                await userManager.AddToRoleAsync(user, role);

            return user;
        }

        public static async Task MigrateLegacyUnitsAsync(ApplicationDbContext context)
        {
            var questionsToMigrate = await context.Questions
                .Include(q => q.QuestionBank)
                .Where(q => q.SyllabusUnitId == null && q.Unit != null && q.Unit.Trim() != "")
                .ToListAsync();

            if (!questionsToMigrate.Any()) return;

            foreach (var q in questionsToMigrate)
            {
                var subjectId = q.QuestionBank?.SubjectId;
                if (subjectId == null) continue;

                var unitText = q.Unit.Trim();
                int unitNumber = 1;
                string title = unitText;

                var match = System.Text.RegularExpressions.Regex.Match(unitText, @"^Unit\s+(\d+)\s*[:\-]?\s*(.*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    int.TryParse(match.Groups[1].Value, out unitNumber);
                    title = match.Groups[2].Value.Trim();
                    if (string.IsNullOrEmpty(title))
                    {
                        title = $"Unit {unitNumber}";
                    }
                }
                else
                {
                    var numMatch = System.Text.RegularExpressions.Regex.Match(unitText, @"^\d+$");
                    if (numMatch.Success)
                    {
                        int.TryParse(unitText, out unitNumber);
                        title = $"Unit {unitNumber}";
                    }
                }

                var existingUnit = await context.SyllabusUnits
                    .FirstOrDefaultAsync(u => u.SubjectId == subjectId.Value && (u.UnitNumber == unitNumber || u.Title == title));

                if (existingUnit != null)
                {
                    q.SyllabusUnitId = existingUnit.Id;
                }
                else
                {
                    var existsNumber = await context.SyllabusUnits.AnyAsync(u => u.SubjectId == subjectId.Value && u.UnitNumber == unitNumber);
                    var existsTitle = await context.SyllabusUnits.AnyAsync(u => u.SubjectId == subjectId.Value && u.Title == title);

                    if (!existsNumber && !existsTitle)
                    {
                        var newUnit = new SyllabusUnit
                        {
                            SubjectId = subjectId.Value,
                            UnitNumber = unitNumber,
                            Title = title,
                            IsActive = true,
                            CreatedAt = DateTime.UtcNow
                        };
                        context.SyllabusUnits.Add(newUnit);
                        await context.SaveChangesAsync();
                        
                        q.SyllabusUnitId = newUnit.Id;
                    }
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
