using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineSinavPortali.Migrations
{
    /// <inheritdoc />
    public partial class AddExamDeadlines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeadlineUtc",
                table: "ExamAttempts",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DraftAnswersJson",
                table: "ExamAttempts",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempts_DeadlineUtc",
                table: "ExamAttempts",
                column: "DeadlineUtc",
                filter: "[DeadlineUtc] IS NOT NULL AND [SubmittedAtUtc] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ExamAttempts_DeadlineUtc",
                table: "ExamAttempts");

            migrationBuilder.DropColumn(
                name: "DeadlineUtc",
                table: "ExamAttempts");

            migrationBuilder.DropColumn(
                name: "DraftAnswersJson",
                table: "ExamAttempts");
        }
    }
}
