using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Timing;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using TOEIC.Authorization;
using TOEIC.Exams.Dto;

namespace TOEIC.Exams
{
    public interface IExamAppService : IApplicationService
    {
        Task<List<ExamListItemDto>> GetAllAsync();
        Task<ExamDetailDto> GetDetailAsync(int id);
        Task PublishAsync(EntityDto<int> input);
        Task UnpublishAsync(EntityDto<int> input);
        Task<QuestionDetailDto> GetQuestionAsync(int id);
        Task<QuestionDetailDto> UpdateQuestionAsync(UpdateQuestionInput input);
        Task<ExamStatisticsDto> GetStatisticsAsync();
    }

    /// <summary>Chức năng cho giảng viên (quyền Pages.Exams).</summary>
    [AbpAuthorize(PermissionNames.Pages_Exams)]
    public class ExamAppService : TOEICAppServiceBase, IExamAppService
    {
        private readonly IRepository<Exam> _examRepository;
        private readonly IRepository<Question> _questionRepository;
        private readonly IRepository<ExamAttempt> _attemptRepository;
        private readonly IRepository<AttemptAnswer> _answerRepository;

        public ExamAppService(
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

        public async Task<List<ExamListItemDto>> GetAllAsync()
        {
            return await _examRepository.GetAll()
                .OrderByDescending(e => e.CreationTime)
                .Select(e => new ExamListItemDto
                {
                    Id = e.Id,
                    Title = e.Title,
                    QuestionCount = e.Questions.Count,
                    DurationMinutes = e.DurationMinutes,
                    IsPublished = e.IsPublished,
                    CreationTime = e.CreationTime
                })
                .ToListAsync();
        }

        public async Task<ExamDetailDto> GetDetailAsync(int id)
        {
            var exam = await _examRepository.GetAll()
                .Include(e => e.Groups)
                .Include(e => e.Questions).ThenInclude(q => q.Options)
                .AsSplitQuery()
                .FirstOrDefaultAsync(e => e.Id == id)
                ?? throw new UserFriendlyException("Không tìm thấy đề thi.");

            return new ExamDetailDto
            {
                Id = exam.Id,
                Title = exam.Title,
                DurationMinutes = exam.DurationMinutes,
                IsPublished = exam.IsPublished,
                Groups = exam.Groups.OrderBy(g => g.SortOrder).Select(g => new QuestionGroupDto
                {
                    Id = g.Id,
                    Part = g.Part,
                    RangeLabel = g.RangeLabel,
                    PassageText = g.PassageText,
                    SortOrder = g.SortOrder
                }).ToList(),
                Questions = exam.Questions.OrderBy(q => q.Number).Select(MapQuestion).ToList()
            };
        }

        public async Task PublishAsync(EntityDto<int> input)
        {
            var exam = await _examRepository.GetAsync(input.Id);
            var count = await _questionRepository.CountAsync(q => q.ExamId == exam.Id);
            if (count == 0)
            {
                throw new UserFriendlyException("Đề thi chưa có câu hỏi nào, không thể xuất bản.");
            }

            exam.IsPublished = true;
            exam.PublishedTime = Clock.Now;
        }

        public async Task UnpublishAsync(EntityDto<int> input)
        {
            var exam = await _examRepository.GetAsync(input.Id);
            exam.IsPublished = false;
        }

        public async Task<QuestionDetailDto> GetQuestionAsync(int id)
        {
            var question = await _questionRepository.GetAll()
                .Include(q => q.Options)
                .FirstOrDefaultAsync(q => q.Id == id)
                ?? throw new UserFriendlyException("Không tìm thấy câu hỏi.");
            return MapQuestion(question);
        }

        public async Task<QuestionDetailDto> UpdateQuestionAsync(UpdateQuestionInput input)
        {
            var question = await _questionRepository.GetAll()
                .Include(q => q.Options)
                .FirstOrDefaultAsync(q => q.Id == input.Id)
                ?? throw new UserFriendlyException("Không tìm thấy câu hỏi.");

            var options = new Dictionary<string, string>
            {
                ["A"] = input.OptionA?.Trim(),
                ["B"] = input.OptionB?.Trim(),
                ["C"] = input.OptionC?.Trim(),
                ["D"] = input.OptionD?.Trim()
            };

            var empty = options.Where(o => string.IsNullOrEmpty(o.Value)).Select(o => o.Key).ToList();
            if (empty.Any())
            {
                throw new UserFriendlyException($"Vui lòng nhập nội dung đáp án {string.Join(", ", empty)} (không được để trống).");
            }

            if (question.GroupId == null && string.IsNullOrWhiteSpace(input.Content))
            {
                throw new UserFriendlyException("Vui lòng nhập nội dung câu hỏi.");
            }

            var correct = input.CorrectAnswer?.Trim().ToUpperInvariant();
            if (!options.ContainsKey(correct ?? ""))
            {
                throw new UserFriendlyException("Vui lòng chọn đáp án đúng (A–D).");
            }

            question.Content = input.Content?.Trim() ?? "";
            question.CorrectAnswer = correct;
            question.Hint = input.Hint?.Trim();
            question.ShuffleQuestion = input.ShuffleQuestion;
            question.ShuffleAnswers = input.ShuffleAnswers;

            foreach (var (label, content) in options)
            {
                var option = question.Options.FirstOrDefault(o => o.Label == label);
                if (option == null)
                {
                    question.Options.Add(new QuestionOption { QuestionId = question.Id, Label = label, Content = content });
                }
                else
                {
                    option.Content = content;
                }
            }

            await CurrentUnitOfWork.SaveChangesAsync();
            return MapQuestion(question);
        }

        public async Task<ExamStatisticsDto> GetStatisticsAsync()
        {
            var now = Clock.Now;
            var thisMonth = new DateTime(now.Year, now.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);

            var attempts = await _attemptRepository.GetAll()
                .Where(a => a.SubmitTime != null)
                .Select(a => new
                {
                    a.ExamId,
                    SubmitTime = a.SubmitTime.Value,
                    a.CorrectCount,
                    Total = a.CorrectCount + a.WrongCount + a.SkippedCount
                })
                .ToListAsync();

            var scored = attempts
                .Select(a => new { a.ExamId, a.SubmitTime, Score = ExamScoring.ToReadingScore(a.CorrectCount, a.Total) })
                .ToList();

            var thisMonthAttempts = scored.Where(a => a.SubmitTime >= thisMonth).ToList();
            var lastMonthAttempts = scored.Where(a => a.SubmitTime >= lastMonth && a.SubmitTime < thisMonth).ToList();

            var exams = await _examRepository.GetAll()
                .OrderByDescending(e => e.CreationTime)
                .Select(e => new { e.Id, e.Title, e.IsPublished })
                .ToListAsync();

            var result = new ExamStatisticsDto
            {
                AttemptCount = scored.Count,
                AttemptChangePercent = lastMonthAttempts.Count == 0
                    ? null
                    : Math.Round((thisMonthAttempts.Count - lastMonthAttempts.Count) * 100.0 / lastMonthAttempts.Count, 1),
                AverageScore = scored.Count == 0 ? 0 : (int)Math.Round(scored.Average(a => a.Score)),
                AverageScoreChange = thisMonthAttempts.Count == 0 || lastMonthAttempts.Count == 0
                    ? null
                    : (int)Math.Round(thisMonthAttempts.Average(a => a.Score) - lastMonthAttempts.Average(a => a.Score)),
                PublishedCount = exams.Count(e => e.IsPublished),
                DraftCount = exams.Count(e => !e.IsPublished),
                ScoreByExam = exams.Select(e =>
                {
                    var list = scored.Where(a => a.ExamId == e.Id).ToList();
                    return new ExamScoreBarDto
                    {
                        ExamId = e.Id,
                        Title = e.Title,
                        AttemptCount = list.Count,
                        AverageScore = list.Count == 0 ? null : (int)Math.Round(list.Average(a => a.Score))
                    };
                }).ToList()
            };

            // Top 10 câu sai nhiều nhất (chỉ tính bài đã nộp; bỏ qua cũng tính là sai)
            var wrongStats = await (
                    from ans in _answerRepository.GetAll()
                    join att in _attemptRepository.GetAll() on ans.AttemptId equals att.Id
                    where att.SubmitTime != null
                    group ans by ans.QuestionId into g
                    select new { QuestionId = g.Key, Total = g.Count(), Wrong = g.Count(x => !x.IsCorrect) })
                .Where(x => x.Wrong > 0)
                .OrderByDescending(x => (double)x.Wrong / x.Total)
                .ThenByDescending(x => x.Total)
                .Take(10)
                .ToListAsync();

            var questionIds = wrongStats.Select(x => x.QuestionId).ToList();
            var questions = await _questionRepository.GetAll()
                .Where(q => questionIds.Contains(q.Id))
                .Select(q => new { q.Id, q.Number, q.Part, q.Content, q.CorrectAnswer, q.ExamId })
                .ToListAsync();

            result.TopWrongQuestions = wrongStats
                .Select(w =>
                {
                    var q = questions.FirstOrDefault(x => x.Id == w.QuestionId);
                    if (q == null) return null;
                    return new WrongQuestionDto
                    {
                        QuestionId = q.Id,
                        Number = q.Number,
                        Part = q.Part,
                        Content = q.Content,
                        CorrectAnswer = q.CorrectAnswer,
                        ExamTitle = exams.FirstOrDefault(e => e.Id == q.ExamId)?.Title,
                        WrongPercent = Math.Round(w.Wrong * 100.0 / w.Total, 1)
                    };
                })
                .Where(x => x != null)
                .ToList();

            return result;
        }

        private static QuestionDetailDto MapQuestion(Question q)
        {
            return new QuestionDetailDto
            {
                Id = q.Id,
                GroupId = q.GroupId,
                Part = q.Part,
                Number = q.Number,
                Content = q.Content,
                CorrectAnswer = q.CorrectAnswer,
                Hint = q.Hint,
                ShuffleQuestion = q.ShuffleQuestion,
                ShuffleAnswers = q.ShuffleAnswers,
                Options = q.Options.OrderBy(o => o.Label)
                    .Select(o => new OptionDto { Label = o.Label, Content = o.Content })
                    .ToList()
            };
        }
    }
}
