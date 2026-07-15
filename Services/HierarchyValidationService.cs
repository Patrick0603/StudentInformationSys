using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;

namespace StudentInformationSys.Services;

public sealed class HierarchyValidationService(ApplicationDbContext context)
{
    public async Task<string?> ValidateStudentAsync(int courseId, int? branchId, int? semesterId, int? academicYearId)
    {
        if (!await context.Courses.AnyAsync(c => c.Id == courseId && c.IsActive))
            return "Select a valid course.";
        if (branchId != null && !await context.Branches.AnyAsync(b => b.Id == branchId && b.IsActive && b.CourseId == courseId))
            return "The selected branch does not belong to the selected course.";
        if (semesterId != null && !await context.Semesters.AnyAsync(s => s.Id == semesterId && s.IsActive))
            return "Select a valid semester.";
        if (academicYearId != null && !await context.AcademicYears.AnyAsync(a => a.Id == academicYearId && a.IsActive))
            return "Select a valid academic year.";
        return null;
    }

    public async Task<string?> ValidateSubjectAsync(int courseId, int? branchId, int semesterId, int? facultyMemberId, int departmentId)
    {
        if (!await context.Courses.AnyAsync(c => c.Id == courseId && c.IsActive))
            return "Select a valid course.";
        if (branchId != null && !await context.Branches.AnyAsync(b => b.Id == branchId && b.IsActive && b.CourseId == courseId))
            return "The selected branch does not belong to the selected course.";
        if (!await context.Semesters.AnyAsync(s => s.Id == semesterId && s.IsActive))
            return "Select a valid semester.";

        if (facultyMemberId != null)
        {
            var faculty = await context.FacultyMembers.FirstOrDefaultAsync(f => f.Id == facultyMemberId);
            if (faculty == null || !faculty.IsActive)
                return "Assigned Teacher does not exist or is inactive.";
            if (faculty.DepartmentId != departmentId)
                return "Teacher must belong to the Subject's faculty/department.";
        }

        return null;
    }
}
