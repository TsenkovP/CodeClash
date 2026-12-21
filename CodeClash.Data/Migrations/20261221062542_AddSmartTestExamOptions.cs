using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CodeClash.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSmartTestExamOptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "OneQuestionPerPage",
                table: "SmartTests",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "QuestionTimeLimitSeconds",
                table: "SmartTests",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShuffleOptions",
                table: "SmartTests",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ShuffleQuestions",
                table: "SmartTests",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "StrictMode",
                table: "SmartTests",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ExitAttempts",
                table: "SmartTestAttempts",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OneQuestionPerPage",
                table: "SmartTests");

            migrationBuilder.DropColumn(
                name: "QuestionTimeLimitSeconds",
                table: "SmartTests");

            migrationBuilder.DropColumn(
                name: "ShuffleOptions",
                table: "SmartTests");

            migrationBuilder.DropColumn(
                name: "ShuffleQuestions",
                table: "SmartTests");

            migrationBuilder.DropColumn(
                name: "StrictMode",
                table: "SmartTests");

            migrationBuilder.DropColumn(
                name: "ExitAttempts",
                table: "SmartTestAttempts");
        }
    }
}
