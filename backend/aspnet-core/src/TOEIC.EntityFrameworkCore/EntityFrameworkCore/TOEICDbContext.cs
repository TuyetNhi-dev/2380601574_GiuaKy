using Abp.Zero.EntityFrameworkCore;
using TOEIC.Authorization.Roles;
using TOEIC.Authorization.Users;
using TOEIC.Exams;
using TOEIC.MultiTenancy;
using Microsoft.EntityFrameworkCore;

namespace TOEIC.EntityFrameworkCore;

public class TOEICDbContext : AbpZeroDbContext<Tenant, Role, User, TOEICDbContext>
{
    /* Define a DbSet for each entity of the application */
    public DbSet<Exam> Exams { get; set; }
    public DbSet<QuestionGroup> QuestionGroups { get; set; }
    public DbSet<Question> Questions { get; set; }
    public DbSet<QuestionOption> QuestionOptions { get; set; }
    public DbSet<ExamAttempt> ExamAttempts { get; set; }
    public DbSet<AttemptAnswer> AttemptAnswers { get; set; }

    public TOEICDbContext(DbContextOptions<TOEICDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Exam>(b =>
        {
            b.ToTable("Exams");
            b.Property(x => x.Title).IsRequired().HasMaxLength(256);

            b.HasMany(x => x.Groups).WithOne()
                .HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Questions).WithOne()
                .HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuestionGroup>(b =>
        {
            b.ToTable("QuestionGroups");
            b.Property(x => x.RangeLabel).HasMaxLength(32);
        });

        modelBuilder.Entity<Question>(b =>
        {
            b.ToTable("Questions");
            b.Property(x => x.CorrectAnswer).IsRequired().HasMaxLength(1);
            b.HasIndex(x => new { x.ExamId, x.Number }).IsUnique();

            // NoAction: tránh lỗi "multiple cascade paths" của SQL Server (Exam -> Group -> Question)
            b.HasOne(x => x.Group).WithMany()
                .HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.NoAction);
            b.HasMany(x => x.Options).WithOne()
                .HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuestionOption>(b =>
        {
            b.ToTable("QuestionOptions");
            b.Property(x => x.Label).IsRequired().HasMaxLength(1);
        });

        modelBuilder.Entity<ExamAttempt>(b =>
        {
            b.ToTable("ExamAttempts");
            b.HasIndex(x => new { x.UserId, x.ExamId });
            b.HasOne(x => x.Exam).WithMany()
                .HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.NoAction);
            b.HasMany(x => x.Answers).WithOne()
                .HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AttemptAnswer>(b =>
        {
            b.ToTable("AttemptAnswers");
            b.Property(x => x.SelectedLabel).HasMaxLength(1);
            b.HasOne(x => x.Question).WithMany()
                .HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.NoAction);
        });
    }
}
