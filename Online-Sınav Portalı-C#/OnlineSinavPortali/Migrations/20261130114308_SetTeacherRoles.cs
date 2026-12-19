using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineSinavPortali.Migrations
{
    /// <inheritdoc />
    public partial class SetTeacherRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE dbo.Users
                SET Role = N'Teacher', IsActive = 0, SessionVersion = NEWID()
                WHERE Role = N'Student';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE dbo.Users
                SET Role = N'Student', SessionVersion = NEWID()
                WHERE Role = N'Teacher';
                """);
        }
    }
}
