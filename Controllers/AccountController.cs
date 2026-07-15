using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using StudentInformationSys.Models.ViewModels;
using StudentInformationSys.Services;

namespace StudentInformationSys.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDbContext _context;
        private readonly EmailService _emailService;
        private readonly OtpService _otpService;
        private readonly HierarchyValidationService _hierarchyValidation;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDbContext context,
            EmailService emailService,
            OtpService otpService,
            HierarchyValidationService hierarchyValidation,
            ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _context = context;
            _emailService = emailService;
            _otpService = otpService;
            _hierarchyValidation = hierarchyValidation;
            _logger = logger;
        }

        // ── Login ─────────────────────────────────────────────────
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            // Check password first without signing in
            var passwordOk = await _userManager.CheckPasswordAsync(user, model.Password);
            if (!passwordOk)
            {
                // Increment lockout counter
                await _userManager.AccessFailedAsync(user);
                if (await _userManager.IsLockedOutAsync(user))
                {
                    ModelState.AddModelError(string.Empty, "Account locked. Please try again later.");
                    return View(model);
                }
                ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                return View(model);
            }

            // Reset lockout on successful password
            await _userManager.ResetAccessFailedCountAsync(user);

            // Sign out first to ensure fresh session
            await _signInManager.SignOutAsync();

            // Check user roles
            var userRoles = await _userManager.GetRolesAsync(user);
            var isSuperAdmin = userRoles.Contains("SuperAdmin");

            // ── SuperAdmin skips OTP entirely ──
            if (isSuperAdmin)
            {
                await _signInManager.SignInAsync(user, model.RememberMe);
                return RedirectToDashboard(user, returnUrl);
            }

            // ── Admin/Faculty/Student: OTP only on first login (when EmailConfirmed = false) ──
            if (user.EmailConfirmed)
            {
                // Already verified - sign in directly
                await _signInManager.SignInAsync(user, model.RememberMe);
                return RedirectToDashboard(user, returnUrl);
            }

            // First time login - require OTP verification
            _logger.LogInformation("OTP required for user {Email} (Role={Roles})",
                user.Email, string.Join(",", userRoles));

            // Send OTP and redirect to verify
            var otp = await _otpService.GenerateOtpAsync(user.Id, user.Email!);
            _logger.LogInformation("OTP generated for user {Email}: {OTP}", user.Email, otp);

            var emailSent = await SendOtpEmailAsync(user.Email!, user.FullName, otp);
            _logger.LogInformation("OTP email send result for {Email}: {Result}", user.Email, emailSent ? "SUCCESS" : "FAILED");

            if (!emailSent)
            {
                // If email fails, show OTP in TempData for development/testing
                TempData["DevOtp"] = otp;
                TempData["EmailError"] = "Email service unavailable. OTP shown below for testing.";
            }
            else
            {
                TempData["OtpSent"] = true;
            }

            return RedirectToAction(nameof(VerifyOtp), new
            {
                userId = user.Id,
                email  = MaskEmail(user.Email!),
                returnUrl
            });
        }

        // ── OTP Verify ────────────────────────────────────────────
        [HttpGet]
        public IActionResult VerifyOtp(string userId, string email, string? returnUrl = null)
        {
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction(nameof(Login));

            ViewData["ReturnUrl"] = returnUrl;
            return View(new VerifyOtpViewModel { UserId = userId, Email = email });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid) return View(model);

            var valid = await _otpService.VerifyOtpAsync(model.UserId, model.OTP);
            _logger.LogInformation("OTP verification for UserId={UserId}, OTP={OTP}: {Result}",
                model.UserId, model.OTP, valid ? "VALID" : "INVALID");

            if (!valid)
            {
                ModelState.AddModelError(nameof(model.OTP), "Invalid or expired OTP. Please try again.");
                return View(model);
            }

            // OTP valid — sign in the user
            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null) return RedirectToAction(nameof(Login));

            // Mark email as confirmed if not already
            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                await _userManager.UpdateAsync(user);
            }

            // Sign in the user after successful OTP verification
            await _signInManager.SignInAsync(user, false);

            TempData["Success"] = "OTP verified successfully. Welcome!";
            return RedirectToDashboard(user, returnUrl);
        }

        // ── Resend OTP ────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendOtp(string userId, string? returnUrl = null)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return RedirectToAction(nameof(Login));

            var otp = await _otpService.GenerateOtpAsync(user.Id, user.Email!);
            var emailSent = await SendOtpEmailAsync(user.Email!, user.FullName, otp);

            if (!emailSent)
            {
                TempData["DevOtp"] = otp;
                TempData["EmailError"] = "Email service unavailable. OTP shown below for testing.";
            }
            else
            {
                TempData["OtpResent"] = "A new OTP has been sent to your email.";
            }

            return RedirectToAction(nameof(VerifyOtp), new
            {
                userId  = user.Id,
                email   = MaskEmail(user.Email!),
                returnUrl
            });
        }

        // ── Logout ────────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        // ── Admin: register user ──────────────────────────────────
        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
        public async Task<IActionResult> Register()
        {
            await PopulateRegisterDropdowns();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin,Admin,GlobalAdmin")]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            await PopulateRegisterDropdowns(model);
            if (!ModelState.IsValid) return View(model);

            if (User.IsInRole("Admin") && !User.IsInRole("SuperAdmin"))
            {
                var currentAdmin = await _userManager.GetUserAsync(User);
                model.CollegeId = currentAdmin?.CollegeId;
            }

            if (model.Role == "Admin")
            {
                if (model.CollegeId == null)
                {
                    ModelState.AddModelError(nameof(model.CollegeId), "College is required for Admin.");
                    return View(model);
                }
            }

            var user = new ApplicationUser
            {
                UserName       = model.Email,
                Email          = model.Email,
                FirstName      = model.FirstName,
                LastName       = model.LastName,
                CollegeId      = model.Role == "Admin" ? model.CollegeId : null,
                EmailConfirmed = true,   // admin-created accounts skip OTP
                IsActive       = true
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                if (await _roleManager.RoleExistsAsync(model.Role))
                    await _userManager.AddToRoleAsync(user, model.Role);

                TempData["Success"] = $"User '{user.FullName}' created with role '{(model.Role == "Faculty" ? "Teacher" : model.Role)}'.";
                return User.IsInRole("SuperAdmin")
                    ? RedirectToAction("Users", "SuperAdmin")
                    : RedirectToAction("Index", "Admin");
            }

            foreach (var e in result.Errors)
                ModelState.AddModelError(string.Empty, e.Description);

            return View(model);
        }

        // ── Public: Student self-registration ─────────────────────
        [HttpGet]
        public async Task<IActionResult> RegisterStudent()
        {
            await PopulateStudentDropdowns(new StudentSelfRegisterViewModel());
            return View(new StudentSelfRegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterStudent(StudentSelfRegisterViewModel model)
        {
            // Check email not already taken
            if (await _userManager.FindByEmailAsync(model.Email) != null)
                ModelState.AddModelError(nameof(model.Email), "This email is already registered.");

            var hierarchyError = model.CourseId is int courseId
                ? await _hierarchyValidation.ValidateStudentAsync(courseId, model.BranchId, model.SemesterId, model.AcademicYearId)
                : "Select a valid course.";
            if (hierarchyError != null) ModelState.AddModelError(string.Empty, hierarchyError);

            if (!ModelState.IsValid)
            {
                await PopulateStudentDropdowns(model);
                return View(model);
            }

            var course = await _context.Courses
                .Include(c => c.Department)
                .FirstOrDefaultAsync(c => c.Id == model.CourseId);
            var collegeId = course?.Department?.CollegeId;

            // Create user account (email confirmed - OTP will be required on first login)
            var user = new ApplicationUser
            {
                UserName       = model.Email,
                Email          = model.Email,
                FirstName      = model.FirstName,
                LastName       = model.LastName,
                CollegeId      = collegeId,
                EmailConfirmed = false,
                IsActive       = true
            };

            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var e in createResult.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);
                await PopulateStudentDropdowns(model);
                return View(model);
            }

            await _userManager.AddToRoleAsync(user, "Student");

            // Create student profile
            _context.Students.Add(new Student
            {
                UserId           = user.Id,
                FirstName        = model.FirstName,
                MiddleName       = model.MiddleName,
                LastName         = model.LastName,
                Email            = model.Email,
                Phone            = model.Phone,
                RollNumber       = model.RollNumber,
                EnrollmentNumber = model.EnrollmentNumber,
                CourseId         = model.CourseId!.Value,
                BranchId         = model.BranchId,
                SemesterId       = model.SemesterId,
                AcademicYearId   = model.AcademicYearId,
                GenderId         = model.GenderId,
                IsActive         = true,
                CreatedAt        = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            // Send OTP and redirect to verification
            var otp = await _otpService.GenerateOtpAsync(user.Id, user.Email!);
            _logger.LogInformation("OTP generated for student registration {Email}: {OTP}", user.Email, otp);

            var emailSent = await SendOtpEmailAsync(user.Email!, user.FullName, otp);
            _logger.LogInformation("OTP email send result for {Email}: {Result}", user.Email, emailSent ? "SUCCESS" : "FAILED");

            if (!emailSent)
            {
                // If email fails, show OTP in TempData for development/testing
                TempData["DevOtp"] = otp;
                TempData["EmailError"] = "Email service unavailable. OTP shown below for testing.";
            }
            else
            {
                TempData["OtpSent"] = true;
            }

            return RedirectToAction(nameof(VerifyOtp), new
            {
                userId = user.Id,
                email  = MaskEmail(user.Email!)
            });
        }

        // ── Public: Faculty self-registration ─────────────────────
        [HttpGet]
        public async Task<IActionResult> RegisterFaculty()
        {
            await PopulateFacultyDropdowns(new FacultySelfRegisterViewModel());
            return View(new FacultySelfRegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterFaculty(FacultySelfRegisterViewModel model)
        {
            if (await _userManager.FindByEmailAsync(model.Email) != null)
                ModelState.AddModelError(nameof(model.Email), "This email is already registered.");

            var collegeExists = model.CollegeId is int collegeId && await _context.Colleges.AnyAsync(c => c.Id == collegeId && c.IsActive);
            if (!collegeExists)
                ModelState.AddModelError(nameof(model.CollegeId), "Select a valid college.");

            var department = model.DepartmentId is int departmentId
                ? await _context.Departments.SingleOrDefaultAsync(d => d.Id == departmentId && d.IsActive && d.CollegeId == model.CollegeId)
                : null;
            if (department == null)
                ModelState.AddModelError(nameof(model.DepartmentId), "Select a valid faculty.");

            var course = model.CourseId is int courseId
                ? await _context.Courses.SingleOrDefaultAsync(c => c.Id == courseId && c.IsActive && c.DepartmentId == model.DepartmentId)
                : null;
            if (course == null)
                ModelState.AddModelError(nameof(model.CourseId), "Select a valid course.");

            if (!ModelState.IsValid)
            {
                await PopulateFacultyDropdowns(model);
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName       = model.Email,
                Email          = model.Email,
                FirstName      = model.FirstName,
                LastName       = model.LastName,
                CollegeId      = model.CollegeId,
                EmailConfirmed = false,
                IsActive       = true
            };

            var createResult = await _userManager.CreateAsync(user, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var e in createResult.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);
                await PopulateFacultyDropdowns(model);
                return View(model);
            }

            await _userManager.AddToRoleAsync(user, "Faculty");

            // Create faculty profile
            _context.FacultyMembers.Add(new FacultyMember
            {
                UserId         = user.Id,
                FirstName      = model.FirstName,
                LastName       = model.LastName,
                Email          = model.Email,
                Phone          = model.Phone,
                Qualification  = model.Qualification,
                Specialization = model.Specialization,
                DepartmentId   = department!.Id,
                CollegeId      = model.CollegeId,
                CourseId       = model.CourseId,
                GenderId       = model.GenderId,
                IsActive       = true,
                CreatedAt      = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            // Send OTP and redirect to verification
            var otp = await _otpService.GenerateOtpAsync(user.Id, user.Email!);
            _logger.LogInformation("OTP generated for faculty registration {Email}: {OTP}", user.Email, otp);

            var emailSent = await SendOtpEmailAsync(user.Email!, user.FullName, otp);
            _logger.LogInformation("OTP email send result for {Email}: {Result}", user.Email, emailSent ? "SUCCESS" : "FAILED");

            if (!emailSent)
            {
                // If email fails, show OTP in TempData for development/testing
                TempData["DevOtp"] = otp;
                TempData["EmailError"] = "Email service unavailable. OTP shown below for testing.";
            }
            else
            {
                TempData["OtpSent"] = true;
            }

            return RedirectToAction(nameof(VerifyOtp), new
            {
                userId = user.Id,
                email  = MaskEmail(user.Email!)
            });
        }

        // ── AJAX: departments by college ────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetDepartmentsByCollege(int collegeId)
        {
            var depts = await _context.Departments
                .Where(d => d.IsActive && d.CollegeId == collegeId)
                .OrderBy(d => d.Name)
                .Select(d => new { d.Id, d.Name })
                .ToListAsync();
            return Json(depts);
        }

        // ── AJAX: courses by department ─────────────────────────────
        [HttpGet]
        public async Task<IActionResult> GetCoursesByDepartment(int departmentId)
        {
            var courses = await _context.Courses
                .Where(c => c.IsActive && c.DepartmentId == departmentId)
                .OrderBy(c => c.Name)
                .Select(c => new { c.Id, c.Name })
                .ToListAsync();
            return Json(courses);
        }

        // ── Access Denied ─────────────────────────────────────────
        [HttpGet]
        public IActionResult AccessDenied() => View();

        // ── Helpers ───────────────────────────────────────────────
        private async Task<IActionResult> RedirectToDashboardAsync(ApplicationUser user, string? returnUrl)
        {
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("SuperAdmin")) return RedirectToAction("Index", "SuperAdmin");
            if (roles.Contains("Admin") || roles.Contains("GlobalAdmin")) return RedirectToAction("Index", "Admin");
            if (roles.Contains("Faculty"))    return RedirectToAction("Index", "Faculty");
            if (roles.Contains("Student"))    return RedirectToAction("Index", "Student");
            return RedirectToLocal(returnUrl);
        }

        private IActionResult RedirectToDashboard(ApplicationUser user, string? returnUrl)
        {
            // Sync version — roles are cached after sign-in
            if (User.IsInRole("SuperAdmin")) return RedirectToAction("Index", "SuperAdmin");
            if (User.IsInRole("Admin") || User.IsInRole("GlobalAdmin")) return RedirectToAction("Index", "Admin");
            if (User.IsInRole("Faculty"))    return RedirectToAction("Index", "Faculty");
            if (User.IsInRole("Student"))    return RedirectToAction("Index", "Student");
            return RedirectToLocal(returnUrl);
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        private static string MaskEmail(string email)
        {
            // Show first 3 chars + domain: pra***@gmail.com
            var at = email.IndexOf('@');
            if (at <= 3) return email;
            return email[..3] + new string('*', at - 3) + email[at..];
        }

        private async Task<bool> SendOtpEmailAsync(string toEmail, string name, string otp)
        {
            var body = $@"
<!DOCTYPE html>
<html>
<body style=""font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;background:#f7f7f8;margin:0;padding:32px 16px;"">
  <div style=""max-width:440px;margin:0 auto;background:#fff;border-radius:12px;border:1px solid #e4e4e7;overflow:hidden;"">
    <div style=""background:#18181b;padding:28px 32px;text-align:center;"">
      <span style=""font-size:28px;"">🎓</span>
      <h2 style=""color:#fff;margin:8px 0 0;font-size:18px;font-weight:700;"">Student Information System</h2>
    </div>
    <div style=""padding:32px;"">
      <p style=""margin:0 0 8px;font-size:15px;color:#18181b;"">Hi <strong>{name}</strong>,</p>
      <p style=""margin:0 0 24px;font-size:14px;color:#52525b;"">Use the OTP below to verify your email address. It expires in <strong>5 minutes</strong>.</p>
      <div style=""text-align:center;margin:0 0 24px;"">
        <span style=""display:inline-block;font-size:32px;font-weight:800;letter-spacing:10px;color:#18181b;background:#f4f4f5;border-radius:10px;padding:16px 28px;border:2px dashed #d4d4d8;"">
          {otp}
        </span>
      </div>
      <p style=""margin:0;font-size:12px;color:#a1a1aa;text-align:center;"">If you did not request this, please ignore this email.</p>
    </div>
  </div>
</body>
</html>";

            return await _emailService.SendEmailAsync(toEmail, "Your OTP — Student Information System", body);
        }

        private async Task PopulateStudentDropdowns(StudentSelfRegisterViewModel model)
        {
            ViewBag.Colleges      = new SelectList(await _context.Colleges.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync(), "Id", "Name", model.CollegeId);
            ViewBag.Courses       = new SelectList(await _context.Courses.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync(), "Id", "Name", model.CourseId);
            ViewBag.Branches      = new SelectList(await _context.Branches.Where(b => b.IsActive).OrderBy(b => b.Name).ToListAsync(), "Id", "Name", model.BranchId);
            ViewBag.AcademicYears = new SelectList(await _context.AcademicYears.Where(a => a.IsActive).OrderByDescending(a => a.StartYear).ToListAsync(), "Id", "Name", model.AcademicYearId);
            ViewBag.Semesters     = new SelectList(await _context.Semesters.Where(s => s.IsActive).OrderBy(s => s.SemesterNumber).ToListAsync(), "Id", "Name", model.SemesterId);
            ViewBag.Genders       = new SelectList(await _context.Genders.Where(g => g.IsActive).OrderBy(g => g.Name).ToListAsync(), "Id", "Name", model.GenderId);
        }

        private async Task PopulateFacultyDropdowns(FacultySelfRegisterViewModel model)
        {
            ViewBag.Colleges = new SelectList(await _context.Colleges.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync(), "Id", "Name", model.CollegeId);

            var departments = model.CollegeId.HasValue
                ? await _context.Departments.Where(d => d.IsActive && d.CollegeId == model.CollegeId.Value).OrderBy(d => d.Name).ToListAsync()
                : new List<Department>();
            ViewBag.Departments = new SelectList(departments, "Id", "Name", model.DepartmentId);

            var courses = model.DepartmentId.HasValue
                ? await _context.Courses.Where(c => c.IsActive && c.DepartmentId == model.DepartmentId.Value).OrderBy(c => c.Name).ToListAsync()
                : new List<Course>();
            ViewBag.Courses = new SelectList(courses, "Id", "Name", model.CourseId);

            ViewBag.Genders = new SelectList(await _context.Genders.Where(g => g.IsActive).OrderBy(g => g.Name).ToListAsync(), "Id", "Name", model.GenderId);
        }

        private async Task PopulateRegisterDropdowns(RegisterViewModel? model = null)
        {
            ViewBag.Roles = new SelectList(
                DbInitializer.Roles
                    .Where(r => r != "SuperAdmin")
                    .Select(r => new { Value = r, Text = r == "Faculty" ? "Teacher" : r }),
                "Value", "Text", model?.Role);

            var colleges = _context.Colleges.Where(c => c.IsActive);
            if (User.IsInRole("Admin") && !User.IsInRole("SuperAdmin"))
            {
                var currentAdmin = await _userManager.GetUserAsync(User);
                colleges = colleges.Where(c => c.Id == currentAdmin!.CollegeId);
            }

            ViewBag.Colleges = new SelectList(await colleges.OrderBy(c => c.Name).ToListAsync(), "Id", "Name", model?.CollegeId);
        }
    }
}
