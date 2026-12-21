using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TOEIC.Exams;

namespace TOEIC.EntityFrameworkCore.Seed.Host;

/// <summary>
/// Seed các lượt làm bài mẫu để màn Kết quả / Thống kê có dữ liệu.
/// Chỉ chạy khi bảng ExamAttempts còn trống. Dữ liệu sinh ngẫu nhiên có seed cố định.
/// </summary>
public class DemoAttemptCreator
{
    private readonly TOEICDbContext _context;

    public DemoAttemptCreator(TOEICDbContext context)
    {
        _context = context;
    }

    public void Create()
    {
        if (_context.ExamAttempts.Any())
        {
            return;
        }

        var userNames = DefaultLmsUserCreator.Students.Select(s => s.UserName.ToUpperInvariant()).ToList();
        var students = _context.Users.IgnoreQueryFilters()
            .Where(u => u.TenantId == null && userNames.Contains(u.NormalizedUserName))
            .ToList();
        if (students.Count == 0)
        {
            return;
        }

        var exams = _context.Exams
            .Include(e => e.Questions)
            .Where(e => e.IsPublished)
            .ToList();

        var rng = new Random(601574);
        var labels = new[] { "A", "B", "C", "D" };

        foreach (var student in students)
        {
            var isNhi = student.UserName == "nhi.nguyen";
            var accuracy = isNhi ? 0.82 : 0.5 + rng.NextDouble() * 0.35;

            foreach (var exam in exams)
            {
                // Nhi chỉ mới làm "ETS TOEIC Reading Test 02 - 2026" (giống app.txt)
                if (isNhi && !exam.Title.Contains("Test 02")) continue;

                var start = exam.CreationTime.Date.AddDays(1 + rng.Next(0, 3)).AddHours(8 + rng.Next(0, 10));
                if (start > DateTime.Now.AddHours(-2)) start = DateTime.Now.AddHours(-2);

                var attempt = new ExamAttempt
                {
                    ExamId = exam.Id,
                    UserId = student.Id,
                    StartTime = start,
                    SubmitTime = start.AddMinutes(40 + rng.Next(0, 35))
                };

                foreach (var q in exam.Questions)
                {
                    var r = rng.NextDouble();
                    string selected;
                    // Câu Part 6 chèn câu & Part 7 khó hơn một chút
                    var acc = accuracy - (q.Part == 7 ? 0.08 : 0) - (q.Part == 6 ? 0.04 : 0);
                    if (r < 0.05) selected = null;
                    else if (r < 0.05 + acc) selected = q.CorrectAnswer;
                    else
                    {
                        var wrong = labels.Where(l => l != q.CorrectAnswer).ToArray();
                        selected = wrong[rng.Next(wrong.Length)];
                    }

                    var isCorrect = selected != null && selected == q.CorrectAnswer;
                    attempt.Answers.Add(new AttemptAnswer
                    {
                        QuestionId = q.Id,
                        SelectedLabel = selected,
                        IsCorrect = isCorrect
                    });

                    if (selected == null) attempt.SkippedCount++;
                    else if (isCorrect) attempt.CorrectCount++;
                    else attempt.WrongCount++;
                }

                _context.ExamAttempts.Add(attempt);
            }
        }

        _context.SaveChanges();
    }
}
