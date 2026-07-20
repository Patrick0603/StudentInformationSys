using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentInformationSys.Migrations
{
    /// <inheritdoc />
    public partial class AddGetMatchingQuestionsSP : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE PROCEDURE sp_GetMatchingQuestions
                    @SubjectId INT,
                    @QuestionType VARCHAR(20),
                    @SyllabusUnitIds VARCHAR(MAX),
                    @BTLevels VARCHAR(MAX),
                    @Difficulties VARCHAR(MAX),
                    @ExcludedQuestionIds VARCHAR(MAX)
                AS
                BEGIN
                    SET NOCOUNT ON;

                    SELECT q.*
                    FROM Questions q
                    INNER JOIN QuestionBankHeaders qb ON q.QuestionBankId = qb.QuestionBankId
                    WHERE q.IsActive = 1
                      AND qb.SubjectId = @SubjectId
                      AND (@QuestionType = 'All' OR q.QuestionType = @QuestionType)
                      AND (
                          @SyllabusUnitIds IS NULL OR @SyllabusUnitIds = '' 
                          OR q.SyllabusUnitId IN (SELECT CAST(value AS INT) FROM STRING_SPLIT(@SyllabusUnitIds, ','))
                      )
                      AND (
                          @BTLevels IS NULL OR @BTLevels = '' 
                          OR LOWER(TRIM(q.BTLevel)) IN (SELECT LOWER(TRIM(value)) FROM STRING_SPLIT(LOWER(@BTLevels), ','))
                      )
                      AND (
                          @Difficulties IS NULL OR @Difficulties = '' 
                          OR LOWER(TRIM(q.Difficulty)) IN (SELECT LOWER(TRIM(value)) FROM STRING_SPLIT(LOWER(@Difficulties), ','))
                      )
                      AND (
                          @ExcludedQuestionIds IS NULL OR @ExcludedQuestionIds = '' 
                          OR q.QuestionId NOT IN (SELECT CAST(value AS INT) FROM STRING_SPLIT(@ExcludedQuestionIds, ','))
                      );
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS sp_GetMatchingQuestions;");
        }
    }
}
