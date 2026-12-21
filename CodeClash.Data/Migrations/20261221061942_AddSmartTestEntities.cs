using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CodeClash.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSmartTestEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPublished",
                table: "CodingProblems",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "SmartTests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    Subject = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: false),
                    DurationMinutes = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmartTests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SmartQuestions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SmartTestId = table.Column<int>(type: "INTEGER", nullable: false),
                    Text = table.Column<string>(type: "TEXT", nullable: false),
                    CodeSnippet = table.Column<string>(type: "TEXT", nullable: true),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    Points = table.Column<int>(type: "INTEGER", nullable: false),
                    OptionA = table.Column<string>(type: "TEXT", nullable: true),
                    OptionB = table.Column<string>(type: "TEXT", nullable: true),
                    OptionC = table.Column<string>(type: "TEXT", nullable: true),
                    OptionD = table.Column<string>(type: "TEXT", nullable: true),
                    CorrectOptionIndex = table.Column<int>(type: "INTEGER", nullable: false),
                    ExpectedOpenAnswer = table.Column<string>(type: "TEXT", nullable: false),
                    Explanation = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmartQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SmartQuestions_SmartTests_SmartTestId",
                        column: x => x.SmartTestId,
                        principalTable: "SmartTests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SmartTestAttempts",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    SmartTestId = table.Column<int>(type: "INTEGER", nullable: false),
                    TestTitle = table.Column<string>(type: "TEXT", nullable: false),
                    StudentName = table.Column<string>(type: "TEXT", nullable: false),
                    SubmittedOn = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TimeSpentSeconds = table.Column<int>(type: "INTEGER", nullable: false),
                    EarnedPoints = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxPoints = table.Column<int>(type: "INTEGER", nullable: false),
                    Percentage = table.Column<double>(type: "REAL", nullable: false),
                    BulgarianGrade = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmartTestAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SmartTestAttempts_SmartTests_SmartTestId",
                        column: x => x.SmartTestId,
                        principalTable: "SmartTests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SmartQuestionAnswers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SmartTestAttemptId = table.Column<string>(type: "TEXT", nullable: false),
                    Number = table.Column<int>(type: "INTEGER", nullable: false),
                    QuestionText = table.Column<string>(type: "TEXT", nullable: false),
                    CodeSnippet = table.Column<string>(type: "TEXT", nullable: true),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    UserAnswer = table.Column<string>(type: "TEXT", nullable: false),
                    CorrectAnswer = table.Column<string>(type: "TEXT", nullable: false),
                    Explanation = table.Column<string>(type: "TEXT", nullable: true),
                    EarnedPoints = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxPoints = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmartQuestionAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SmartQuestionAnswers_SmartTestAttempts_SmartTestAttemptId",
                        column: x => x.SmartTestAttemptId,
                        principalTable: "SmartTestAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SmartQuestionAnswers_SmartTestAttemptId",
                table: "SmartQuestionAnswers",
                column: "SmartTestAttemptId");

            migrationBuilder.CreateIndex(
                name: "IX_SmartQuestions_SmartTestId",
                table: "SmartQuestions",
                column: "SmartTestId");

            migrationBuilder.CreateIndex(
                name: "IX_SmartTestAttempts_SmartTestId",
                table: "SmartTestAttempts",
                column: "SmartTestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SmartQuestionAnswers");

            migrationBuilder.DropTable(
                name: "SmartQuestions");

            migrationBuilder.DropTable(
                name: "SmartTestAttempts");

            migrationBuilder.DropTable(
                name: "SmartTests");

            migrationBuilder.DropColumn(
                name: "IsPublished",
                table: "CodingProblems");
        }
    }
}
