using Microsoft.EntityFrameworkCore;

namespace OnlineSinavPortali.Models;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Option> Options => Set<Option>();
    public DbSet<User> Users => Set<User>();
    public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>();
    public DbSet<ExamAttemptQuestion> ExamAttemptQuestions => Set<ExamAttemptQuestion>();
    public DbSet<ExamAssignment> ExamAssignments => Set<ExamAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Course>(course =>
        {
            course.Property(x => x.Code).HasMaxLength(20);
            course.Property(x => x.Name).HasMaxLength(120);
            course.HasIndex(x => x.Code).IsUnique();
            course.HasMany(x => x.Exams).WithOne(x => x.Course).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Exam>(exam =>
        {
            exam.Property(x => x.Title).HasMaxLength(120);
            exam.ToTable(table => table.HasCheckConstraint("CK_Exams_Duration", "[DurationMinutes] BETWEEN 1 AND 300"));
        });

        modelBuilder.Entity<Question>(question =>
        {
            question.Property(x => x.Text).HasMaxLength(1000);
            question.HasOne(x => x.Photo).WithOne()
                .HasForeignKey<QuestionPhoto>(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
            question.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Questions_Points", "[Points] BETWEEN 1 AND 100");
                table.HasCheckConstraint("CK_Questions_CorrectOption", "[CorrectOptionPosition] BETWEEN 1 AND 4");
            });
        });

        modelBuilder.Entity<QuestionPhoto>(photo =>
        {
            photo.ToTable("QuestionPhotos");
            photo.HasKey(x => x.QuestionId);
            photo.Property(x => x.ContentType).HasMaxLength(32);
        });

        modelBuilder.Entity<Option>(option =>
        {
            option.Property(x => x.Text).HasMaxLength(300);
            option.HasIndex(x => new { x.QuestionId, x.Position }).IsUnique();
            option.ToTable(table => table.HasCheckConstraint("CK_Options_Position", "[Position] BETWEEN 1 AND 4"));
        });

        modelBuilder.Entity<User>(user =>
        {
            user.Property(x => x.UserName).HasMaxLength(60);
            user.Property(x => x.FullName).HasMaxLength(120);
            user.Property(x => x.PasswordHash).HasMaxLength(255).IsConcurrencyToken();
            user.Property(x => x.Role).HasMaxLength(30);
            user.Property(x => x.IsActive).HasDefaultValue(true);
            user.Property(x => x.SessionVersion).IsConcurrencyToken();
            user.HasIndex(x => x.UserName).IsUnique();
        });

        modelBuilder.Entity<ExamAttempt>(attempt =>
        {
            attempt.Property(x => x.ExamTitle).HasMaxLength(120);
            attempt.Property(x => x.CourseName).HasMaxLength(120);
            attempt.Property(x => x.DraftAnswersJson).HasDefaultValue("{}");
            attempt.HasIndex(x => x.DeadlineUtc).HasFilter("[DeadlineUtc] IS NOT NULL AND [SubmittedAtUtc] IS NULL");
            attempt.HasIndex(x => new { x.StudentId, x.ExamId }).IsUnique();
            attempt.HasOne<User>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            attempt.HasOne<Exam>().WithMany().HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.SetNull);
            attempt.HasMany(x => x.Questions).WithOne().HasForeignKey(x => x.ExamAttemptId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ExamAttemptQuestion>(question =>
        {
            question.Property(x => x.Text).HasMaxLength(1000);
            question.Property(x => x.PhotoContentType).HasMaxLength(32);
            question.HasIndex(x => new { x.ExamAttemptId, x.Position }).IsUnique();
        });

        modelBuilder.Entity<ExamAssignment>(assignment =>
        {
            assignment.HasKey(x => new { x.ExamId, x.StudentId });
            assignment.HasOne<Exam>().WithMany().HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
            assignment.HasOne<User>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
