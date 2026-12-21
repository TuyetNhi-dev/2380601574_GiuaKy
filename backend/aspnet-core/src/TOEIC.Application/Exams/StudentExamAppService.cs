using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Runtime.Session;
using Abp.Timing;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using TOEIC.Exams.Dto;

namespace TOEIC.Exams
{
    public interface IStudentExamAppService : IApplicationService
    {
        Task<List<StudentExamDto>> GetExamsAsync();
        Task<int> StartAsync(EntityDto<int> input);
        Task<AttemptDto> GetAttemptAsync(int id);
        Task SaveAnswerAsync(SaveAnswerInput input);
        Task SubmitAsync(EntityDto<int> input);
        Task<AttemptResultDto> GetResultAsync(int id);
    }

    /// <summary>Chức năng làm bài cho sinh viên (mọi user đã đăng nhập).</summary>
    [AbpAuthorize]
    public class StudentExamAppService : TOEICAppServiceBase, IStudentExamAppService
    {
        /// <summary>Cho phép lưu đáp án trễ vài giây do độ trễ mạng.</summary>
        private const int GraceSeconds = 15;

        private readonly IRepository<Exam> _examRepository;
        private readonly IRepository<Question> _questionRepository;
        private readonly IRepository<ExamAttempt> _attemptRepository;
        private readonly IRepository<AttemptAnswer> _answerRepository;

        public StudentExamAppService(
            IRepository<Exam> examRepository,
            IRepository<Question> questionRepository,
            IRepository<ExamAttempt> attemptRepository,
            IRepository<AttemptAnswer> answerRepository)
        {
            _examRepository = examRepository;
            _questionRepository = questionRepository;
            _attemptRepository = attemptRepository;
            _answerRepository = answerRepository;
        }

        public async Task<List<StudentExamDto>> GetExamsAsync()
        {
            var userId = AbpSession.GetUserId();

            // Tự nộp các bài đã hết giờ nhưng chưa nộp
            var openAttempts = await _attemptRepository.GetAll()
                .Include(a => a.Exam)
                .Where(a => a.UserId == userId && a.SubmitTime == null)
                .ToListAsync();
            foreach (var attempt in openAttempts.Where(IsExpired))
            {
                await FinalizeAsync(attempt);
            }

            var exams = await _examRepository.GetAll()
                .Where(e => e.IsPublished)
                .OrderByDescending(e => e.PublishedTime ?? e.CreationTime)
                .Select(e => new { e.Id, e.Title, e.DurationMinutes, QuestionCount = e.Questions.Count })
                .ToListAsync();

            var attempts = await _attemptRepository.GetAll()
                .Where(a => a.UserId == userId)
                .Select(a => new { a.Id, a.ExamId, a.SubmitTime, a.StartTime, a.CorrectCount, a.WrongCount, a.SkippedCount })
                .ToListAsync();

            return exams.Select(e =>
            {
                var mine = attempts.Where(a => a.ExamId == e.Id).ToList();
                var last = mine.Where(a => a.SubmitTime != null).OrderByDescending(a => a.SubmitTime).FirstOrDefault();
                var open = mine.Where(a => a.SubmitTime == null).OrderByDescending(a => a.StartTime).FirstOrDefault();
                return new StudentExamDto
                {
                    Id = e.Id,
                    Title = e.Title,
                    DurationMinutes = e.DurationMinutes,
                    QuestionCount = e.QuestionCount,
                    InProgressAttemptId = open?.Id,
                    LastAttemptId = last?.Id,
                    LastCorrect = last?.CorrectCount,
                    LastTotal = last == null ? null : last.CorrectCount + last.WrongCount + last.SkippedCount
                };
            }).ToList();
        }

        public async Task<int> StartAsync(EntityDto<int> input)
        {
            var userId = AbpSession.GetUserId();
            var exam = await _examRepository.FirstOrDefaultAsync(e => e.Id == input.Id && e.IsPublished)
                ?? throw new UserFriendlyException("Đề thi không tồn tại hoặc đã bị thu hồi.");

            var open = await _attemptRepository.GetAll()
                .Include(a => a.Exam)
                .Where(a => a.UserId == userId && a.ExamId == exam.Id && a.SubmitTime == null)
                .OrderByDescending(a => a.StartTime)
                .FirstOrDefaultAsync();

            if (open != null && !IsExpired(open))
            {
                return open.Id; // tiếp tục bài đang làm
            }
            if (open != null)
            {
                await FinalizeAsync(open);
            }

            return await _attemptRepository.InsertAndGetIdAsync(new ExamAttempt
            {
                ExamId = exam.Id,
                UserId = userId,
                StartTime = Clock.Now
            });
        }

        public async Task<AttemptDto> GetAttemptAsync(int id)
        {
            var attempt = await GetOwnAttemptAsync(id);
            if (attempt.SubmitTime == null && IsExpired(attempt))
            {
                await FinalizeAsync(attempt);
            }

            var questions = await LoadQuestionsAsync(attempt.ExamId);
            var groups = questions.Where(q => q.Group != null).Select(q => q.Group).Distinct()
                .OrderBy(g => g.SortOrder).ToList();
            var selected = attempt.Answers.ToDictionary(a => a.QuestionId, a => a.SelectedLabel);

            var layout = AttemptLayout.Build(attempt.Id, questions);

            return new AttemptDto
            {
                AttemptId = attempt.Id,
                ExamId = attempt.ExamId,
                ExamTitle = attempt.Exam.Title,
                DurationMinutes = attempt.Exam.DurationMinutes,
                IsSubmitted = attempt.SubmitTime != null,
                RemainingSeconds = Math.Max(0, (int)(Deadline(attempt) - Clock.Now).TotalSeconds),
                Passages = groups.Select(g => new AttemptPassageDto
                {
                    Id = g.Id,
                    RangeLabel = g.RangeLabel,
                    PassageText = g.PassageText
                }).ToList(),
                Questions = layout.Select(slot => new AttemptQuestionDto
                {
                    QuestionId = slot.Question.Id,
                    Number = slot.DisplayNumber,
                    Part = slot.Question.Part,
                    GroupId = slot.Question.GroupId,
                    Content = slot.Question.Content,
                    Hint = slot.Question.Hint,
                    SelectedLabel = selected.GetValueOrDefault(slot.Question.Id),
                    Options = slot.OrderedOptions.Select((o, i) => new AttemptOptionDto
                    {
                        Label = o.Label,
                        DisplayLabel = AttemptLayout.Labels[i],
                        Content = o.Content
                    }).ToList()
                }).ToList()
            };
        }

        public async Task SaveAnswerAsync(SaveAnswerInput input)
        {
            var attempt = await GetOwnAttemptAsync(input.AttemptId);
            if (attempt.SubmitTime != null)
            {
                throw new UserFriendlyException("Bài làm đã được nộp, các đáp án đã bị khóa.");
            }
            if (Clock.Now > Deadline(attempt).AddSeconds(GraceSeconds))
            {
                await FinalizeAsync(attempt);
                throw new UserFriendlyException("Đã hết giờ – bài làm đã được tự động nộp.");
            }

            var question = await _questionRepository.FirstOrDefaultAsync(q => q.Id == input.QuestionId && q.ExamId == attempt.ExamId)
                ?? throw new UserFriendlyException("Câu hỏi không thuộc đề thi này.");

            var label = string.IsNullOrWhiteSpace(input.SelectedLabel) ? null : input.SelectedLabel.Trim().ToUpperInvariant();
            if (label != null && !AttemptLayout.Labels.Contains(label))
            {
                throw new UserFriendlyException("Đáp án không hợp lệ.");
            }

            var answer = attempt.Answers.FirstOrDefault(a => a.QuestionId == question.Id);
            if (answer == null)
            {
                await _answerRepository.InsertAsync(new AttemptAnswer
                {
                    AttemptId = attempt.Id,
                    QuestionId = question.Id,
                    SelectedLabel = label,
                    IsCorrect = label == question.CorrectAnswer
                });
            }
            else
            {
                answer.SelectedLabel = label;
                answer.IsCorrect = label == question.CorrectAnswer;
            }
        }

        public async Task SubmitAsync(EntityDto<int> input)
        {
            var attempt = await GetOwnAttemptAsync(input.Id);
            if (attempt.SubmitTime == null)
            {
                await FinalizeAsync(attempt);
            }
        }

        public async Task<AttemptResultDto> GetResultAsync(int id)
        {
            var attempt = await GetOwnAttemptAsync(id);
            if (attempt.SubmitTime == null)
            {
                if (!IsExpired(attempt))
                {
                    throw new UserFriendlyException("Bài làm chưa được nộp.");
                }
                await FinalizeAsync(attempt);
            }

            var questions = await LoadQuestionsAsync(attempt.ExamId);
            var answers = attempt.Answers.ToDictionary(a => a.QuestionId);
            var layout = AttemptLayout.Build(attempt.Id, questions);
            var total = attempt.CorrectCount + attempt.WrongCount + attempt.SkippedCount;

            return new AttemptResultDto
            {
                AttemptId = attempt.Id,
                ExamTitle = attempt.Exam.Title,
                Total = total,
                CorrectCount = attempt.CorrectCount,
                WrongCount = attempt.WrongCount,
                SkippedCount = attempt.SkippedCount,
                Score = ExamScoring.ToReadingScore(attempt.CorrectCount, total),
                Items = layout.Select(slot =>
                {
                    answers.TryGetValue(slot.Question.Id, out var ans);
                    var selected = ans?.SelectedLabel;
                    return new AttemptResultItemDto
                    {
                        Number = slot.DisplayNumber,
                        Part = slot.Question.Part,
                        SelectedLabel = slot.ToDisplayLabel(selected),
                        CorrectLabel = slot.ToDisplayLabel(slot.Question.CorrectAnswer),
                        Status = selected == null ? "skipped" : ans.IsCorrect ? "correct" : "wrong"
                    };
                }).ToList()
            };
        }

        // ----------------------------------------------------------------

        private async Task<ExamAttempt> GetOwnAttemptAsync(int attemptId)
        {
            var userId = AbpSession.GetUserId();
            return await _attemptRepository.GetAll()
                .Include(a => a.Exam)
                .Include(a => a.Answers)
                .FirstOrDefaultAsync(a => a.Id == attemptId && a.UserId == userId)
                ?? throw new UserFriendlyException("Không tìm thấy bài làm.");
        }

        private async Task<List<Question>> LoadQuestionsAsync(int examId)
        {
            return await _questionRepository.GetAll()
                .Include(q => q.Options)
                .Include(q => q.Group)
                .Where(q => q.ExamId == examId)
                .AsSplitQuery()
                .ToListAsync();
        }

        private static DateTime Deadline(ExamAttempt attempt) => attempt.StartTime.AddMinutes(attempt.Exam.DurationMinutes);

        private static bool IsExpired(ExamAttempt attempt) => Clock.Now >= Deadline(attempt);

        /// <summary>Chấm điểm và khóa bài làm. Câu chưa chọn được ghi nhận là "bỏ qua".</summary>
        private async Task FinalizeAsync(ExamAttempt attempt)
        {
            var questions = await _questionRepository.GetAll()
                .Where(q => q.ExamId == attempt.ExamId)
                .Select(q => new { q.Id, q.CorrectAnswer })
                .ToListAsync();

            var answers = await _answerRepository.GetAll().Where(a => a.AttemptId == attempt.Id).ToListAsync();

            int correct = 0, wrong = 0, skipped = 0;
            foreach (var q in questions)
            {
                var ans = answers.FirstOrDefault(a => a.QuestionId == q.Id);
                if (ans == null)
                {
                    ans = new AttemptAnswer { AttemptId = attempt.Id, QuestionId = q.Id };
                    await _answerRepository.InsertAsync(ans);
                    attempt.Answers.Add(ans);
                }

                ans.IsCorrect = ans.SelectedLabel != null && ans.SelectedLabel == q.CorrectAnswer;
                if (ans.SelectedLabel == null) skipped++;
                else if (ans.IsCorrect) correct++;
                else wrong++;
            }

            var deadline = Deadline(attempt);
            attempt.SubmitTime = Clock.Now > deadline ? deadline : Clock.Now;
            attempt.CorrectCount = correct;
            attempt.WrongCount = wrong;
            attempt.SkippedCount = skipped;

            await CurrentUnitOfWork.SaveChangesAsync();
        }
    }
}
