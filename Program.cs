using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StudentInformationSys.Data;
using StudentInformationSys.Models;
using StudentInformationSys.Services;
using StudentInformationSys.Services.Api;
using StudentInformationSys.Authentication;
using Scalar.AspNetCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

public partial class Program
{
    private static async Task Main(string[] args)
    {
        // QuestPDF License setup
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

        var builder = WebApplication.CreateBuilder(args);

        // EF Core + SQL Server
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

        // ASP.NET Core Identity
        builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequiredLength = 6;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.SignIn.RequireConfirmedAccount = false;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        // Cookie config
        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
        });

        builder.Services.Configure<EmailSettings>(
            builder.Configuration.GetSection("EmailSettings"));

        builder.Services.AddScoped<EmailService>();
        builder.Services.AddScoped<OtpService>();
        builder.Services.AddScoped<HierarchyValidationService>();
        builder.Services.AddScoped<TextExtractionService>();
        builder.Services.AddScoped<QuestionParserService>();
        builder.Services.AddHttpClient<AIQuestionGenerationService>();
        builder.Services.AddScoped<SemanticAnalysisService>();
        builder.Services.AddScoped<RandomizationService>();
        builder.Services.AddScoped<QuestionSelectionService>();
        builder.Services.AddScoped<PdfGenerationService>();
        builder.Services.AddScoped<PaperGenerationService>();

        // Student API Services & Security
        builder.Services.AddScoped<IStudentApiService, StudentApiService>();
        builder.Services.AddAuthentication()
            .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
                ApiKeyAuthenticationOptions.DefaultScheme, options => { });

        builder.Services.AddProblemDetails();
        builder.Services.AddOpenApi();

        builder.Services.AddCors(options =>
        {
            options.AddPolicy("ThirdPartyApiCorsPolicy", policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyHeader()
                      .WithMethods("GET");
            });
        });

        builder.Services.AddRateLimiter(options =>
        {
            options.AddFixedWindowLimiter("ApiFixedWindow", opt =>
            {
                opt.Window = TimeSpan.FromMinutes(1);
                opt.PermitLimit = 60;
                opt.QueueLimit = 0;
            });
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        });

        builder.Services.AddControllersWithViews();

        var app = builder.Build();

        // Configure the HTTP request pipeline
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseCors("ThirdPartyApiCorsPolicy");
        app.UseRateLimiter();
        app.UseRouting();

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapOpenApi();
        app.MapScalarApiReference();

        app.MapStaticAssets();


        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}")
            .WithStaticAssets();

        // Seed database
        using (var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            try
            {
                var context = services.GetRequiredService<ApplicationDbContext>();
                await context.Database.MigrateAsync();

                // Ensure default test API client is seeded for API testing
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

                var configuration = services.GetRequiredService<IConfiguration>();

                if (configuration.GetValue<bool>("SeedDatabase", true))
                {
                    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
                    await DbInitializer.SeedRolesAndSuperAdminAsync(context, roleManager, userManager);
                }
                // Import DBMS questions
                var ocrPath = Path.Combine(Directory.GetCurrentDirectory(), "dbms_ocr.txt");
                if (File.Exists(ocrPath))
                {
                    await ImportDbmsQuestionsAsync(context, ocrPath);
                }
            }
            catch (Exception ex)
            {
                var logger = services.GetRequiredService<ILogger<Program>>();
                logger.LogError(ex, "An error occurred seeding the database.");
            }
        }

        app.Run();
    }

    public static async Task ImportDbmsQuestionsAsync(ApplicationDbContext context, string filePath)
    {
        var content = await File.ReadAllTextAsync(filePath);
        var subject = await context.Subjects.FirstOrDefaultAsync(s => s.Code == "CS-301");
        if (subject == null) return;

        var academicYear = await context.AcademicYears.FirstOrDefaultAsync(a => a.IsActive) 
                           ?? await context.AcademicYears.FirstOrDefaultAsync();
        if (academicYear == null) return;

        var qbHeader = await context.QuestionBankHeaders.FirstOrDefaultAsync(q => q.SubjectId == subject.Id);
        if (qbHeader == null)
        {
            qbHeader = new QuestionBankHeader
            {
                SubjectId = subject.Id,
                Name = "DBMS Question Bank",
                SemesterId = subject.SemesterId,
                AcademicYearId = academicYear.Id,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            context.QuestionBankHeaders.Add(qbHeader);
            await context.SaveChangesAsync();
        }

        var units = new Dictionary<int, SyllabusUnit>();
        var unitTitles = new Dictionary<int, string>
        {
            { 1, "Introduction to DBMS & Relational Model" },
            { 2, "SQL and Normalization" },
            { 3, "Transaction Management & Concurrency Control" },
            { 4, "Storage, Indexing & Advanced Topics" }
        };

        foreach (var kvp in unitTitles)
        {
            var unit = await context.SyllabusUnits.FirstOrDefaultAsync(u => u.SubjectId == subject.Id && u.UnitNumber == kvp.Key);
            if (unit == null)
            {
                unit = new SyllabusUnit
                {
                    SubjectId = subject.Id,
                    UnitNumber = kvp.Key,
                    Title = kvp.Value,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                context.SyllabusUnits.Add(unit);
                await context.SaveChangesAsync();
            }
            units[kvp.Key] = unit;
        }

        var pratikUser = await context.Users.FirstOrDefaultAsync(u => 
            u.Email.Contains("pratik") || 
            (u.FirstName != null && u.FirstName.ToLower().Contains("pratik")) ||
            (u.LastName != null && u.LastName.ToLower().Contains("kawade")));

        var facultyUser = pratikUser 
                            ?? await context.Users.FirstOrDefaultAsync(u => u.Email == "faculty@coep.edu")
                            ?? await context.Users.FirstOrDefaultAsync();
        string? facultyUserId = facultyUser?.Id;

        // Update any existing questions in this bank to belong to this faculty
        if (facultyUserId != null)
        {
            var existingDbmsQuestions = await context.Questions
                .Where(q => q.QuestionBankId == qbHeader.QuestionBankId && q.CreatedById != facultyUserId)
                .ToListAsync();
            if (existingDbmsQuestions.Any())
            {
                foreach (var eq in existingDbmsQuestions)
                {
                    eq.CreatedById = facultyUserId;
                }
                await context.SaveChangesAsync();
                Console.WriteLine($"[IMPORTER] Successfully reassigned {existingDbmsQuestions.Count} questions to faculty user {facultyUser?.Email}");
            }
        }

        var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        var questionsDict = new Dictionary<int, Question>();
        var answers = new Dictionary<int, (string? CorrectOption, string? CorrectAnswer)>();

        bool inAnswerKey = false;
        foreach (var line in lines)
        {
            if (line.Contains("=== ANSWER KEY ==="))
            {
                inAnswerKey = true;
                continue;
            }
            if (!inAnswerKey) continue;

            var mcqAnsMatch = System.Text.RegularExpressions.Regex.Match(line, @"^Q(\d+)\.\s*Correct\s+answer:\s*\(?([A-D])\)?", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (mcqAnsMatch.Success)
            {
                int qNum = int.Parse(mcqAnsMatch.Groups[1].Value);
                string correctLetter = mcqAnsMatch.Groups[2].Value.ToUpper();
                string optNum = correctLetter switch
                {
                    "A" => "1",
                    "B" => "2",
                    "C" => "3",
                    "D" => "4",
                    _ => "1"
                };
                answers[qNum] = (optNum, null);
                continue;
            }

            var textAnsMatch = System.Text.RegularExpressions.Regex.Match(line, @"^Q(\d+)\.\s*Key\s+points:\s*(.*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (textAnsMatch.Success)
            {
                int qNum = int.Parse(textAnsMatch.Groups[1].Value);
                string ansText = textAnsMatch.Groups[2].Value.Trim();
                answers[qNum] = (null, ansText);
                continue;
            }
        }

        int currentUnit = 1;
        Question? currentQ = null;

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line)) continue;
            if (line.Contains("=== ANSWER KEY ===")) break;

            var unitMatch = System.Text.RegularExpressions.Regex.Match(line, @"^Unit\s+(\d+)\s*[:\-]\s*(.*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (unitMatch.Success)
            {
                currentUnit = int.Parse(unitMatch.Groups[1].Value);
                continue;
            }

            var qStartMatch = System.Text.RegularExpressions.Regex.Match(line, @"^Q(\d+)\.\s*\[(MCQ|Text)\]\s*\|\s*(BT\d)[^|]*\|\s*Difficulty:\s*(Easy|Medium|Hard)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (qStartMatch.Success)
            {
                int qNum = int.Parse(qStartMatch.Groups[1].Value);
                string type = qStartMatch.Groups[2].Value.ToUpper() == "MCQ" ? "MCQ" : "Text";
                string bt = qStartMatch.Groups[3].Value.ToUpper();
                string diff = qStartMatch.Groups[4].Value;

                currentQ = new Question
                {
                    QuestionBankId = qbHeader.QuestionBankId,
                    QuestionType = type,
                    SyllabusUnitId = units.ContainsKey(currentUnit) ? units[currentUnit].Id : (int?)null,
                    BTLevel = bt,
                    Difficulty = diff,
                    QuestionText = "",
                    IsActive = true,
                    CreatedById = facultyUserId,
                    CreatedDate = DateTime.Now,
                    ModifiedDate = DateTime.Now
                };
                questionsDict[qNum] = currentQ;
                continue;
            }

            if (currentQ != null)
            {
                var optMatch = System.Text.RegularExpressions.Regex.Match(line, @"^\s*\(([A-D])\)\s*(.*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (optMatch.Success && currentQ.QuestionType == "MCQ")
                {
                    string letter = optMatch.Groups[1].Value.ToUpper();
                    string text = optMatch.Groups[2].Value.Trim();
                    if (letter == "A") currentQ.Option1 = text;
                    else if (letter == "B") currentQ.Option2 = text;
                    else if (letter == "C") currentQ.Option3 = text;
                    else if (letter == "D") currentQ.Option4 = text;
                }
                else
                {
                    if (string.IsNullOrEmpty(currentQ.QuestionText))
                    {
                        currentQ.QuestionText = line;
                    }
                    else
                    {
                        currentQ.QuestionText += " " + line;
                    }
                }
            }
        }

        foreach (var kvp in answers)
        {
            if (questionsDict.ContainsKey(kvp.Key))
            {
                var q = questionsDict[kvp.Key];
                if (q.QuestionType == "MCQ")
                {
                    q.CorrectOption = int.Parse(kvp.Value.CorrectOption!);
                }
            }
        }

        var existingTexts = await context.Questions
            .Where(q => q.QuestionBankId == qbHeader.QuestionBankId)
            .Select(q => q.QuestionText.Trim().ToLower())
            .ToListAsync();

        int added = 0;
        foreach (var kvp in questionsDict)
        {
            var q = kvp.Value;
            q.QuestionText = q.QuestionText.Trim();
            if (!existingTexts.Contains(q.QuestionText.ToLower()))
            {
                context.Questions.Add(q);
                added++;
            }
        }

        try
        {
            if (added > 0)
            {
                await context.SaveChangesAsync();
                Console.WriteLine($"[IMPORTER] Successfully imported {added} DBMS questions into the database!");
            }
            else
            {
                Console.WriteLine("[IMPORTER] All DBMS questions are already present in the database.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[IMPORTER ERROR] SaveChanges failed: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[IMPORTER INNER ERROR] {ex.InnerException.Message}");
            }
            throw;
        }
    }
}
