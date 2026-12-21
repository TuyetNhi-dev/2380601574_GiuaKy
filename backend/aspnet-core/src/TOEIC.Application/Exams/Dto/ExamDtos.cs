using System;
using System.Collections.Generic;

namespace TOEIC.Exams.Dto
{
    // ===================== Giảng viên =====================

    public class ExamListItemDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int QuestionCount { get; set; }
        public int DurationMinutes { get; set; }
        public bool IsPublished { get; set; }
        public DateTime CreationTime { get; set; }
    }

    public class OptionDto
    {
        public string Label { get; set; }
        public string Content { get; set; }
    }

    public class QuestionDetailDto
    {
        public int Id { get; set; }
        public int? GroupId { get; set; }
        public int Part { get; set; }
        public int Number { get; set; }
        public string Content { get; set; }
        public string CorrectAnswer { get; set; }
        public string Hint { get; set; }
        public bool ShuffleQuestion { get; set; }
        public bool ShuffleAnswers { get; set; }
        public List<OptionDto> Options { get; set; } = new();
    }

    public class QuestionGroupDto
    {
        public int Id { get; set; }
        public int Part { get; set; }
        public string RangeLabel { get; set; }
        public string PassageText { get; set; }
        public int SortOrder { get; set; }
    }

    public class ExamDetailDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int DurationMinutes { get; set; }
        public bool IsPublished { get; set; }
        public List<QuestionGroupDto> Groups { get; set; } = new();
        public List<QuestionDetailDto> Questions { get; set; } = new();
    }

    public class UpdateQuestionInput
    {
        public int Id { get; set; }
        public string Content { get; set; }
        public string OptionA { get; set; }
        public string OptionB { get; set; }
        public string OptionC { get; set; }
        public string OptionD { get; set; }
        public string CorrectAnswer { get; set; }
        public string Hint { get; set; }
        public bool ShuffleQuestion { get; set; }
        public bool ShuffleAnswers { get; set; }
    }

    public class ExamStatisticsDto
    {
        public int AttemptCount { get; set; }
        /// <summary>% thay đổi số lượt làm bài tháng này so với tháng trước (null nếu tháng trước = 0).</summary>
        public double? AttemptChangePercent { get; set; }
        public int AverageScore { get; set; }
        /// <summary>Chênh lệch điểm TB tháng này so với tháng trước (null nếu thiếu dữ liệu).</summary>
        public int? AverageScoreChange { get; set; }
        public int PublishedCount { get; set; }
        public int DraftCount { get; set; }
        public List<ExamScoreBarDto> ScoreByExam { get; set; } = new();
        public List<WrongQuestionDto> TopWrongQuestions { get; set; } = new();
    }

    public class ExamScoreBarDto
    {
        public int ExamId { get; set; }
        public string Title { get; set; }
        public int? AverageScore { get; set; }
        public int AttemptCount { get; set; }
    }

    public class WrongQuestionDto
    {
        public int QuestionId { get; set; }
        public int Number { get; set; }
        public int Part { get; set; }
        public string Content { get; set; }
        public string ExamTitle { get; set; }
        public double WrongPercent { get; set; }
        public string CorrectAnswer { get; set; }
    }

    // ===================== Sinh viên =====================

    public class StudentExamDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int QuestionCount { get; set; }
        public int DurationMinutes { get; set; }
        public int? InProgressAttemptId { get; set; }
        public int? LastAttemptId { get; set; }
        public int? LastCorrect { get; set; }
        public int? LastTotal { get; set; }
    }

    public class AttemptOptionDto
    {
        /// <summary>Nhãn gốc (gửi lên server khi chọn).</summary>
        public string Label { get; set; }
        /// <summary>Nhãn hiển thị A–D sau khi hoán vị.</summary>
        public string DisplayLabel { get; set; }
        public string Content { get; set; }
    }

    public class AttemptQuestionDto
    {
        public int QuestionId { get; set; }
        public int Number { get; set; }
        public int Part { get; set; }
        public int? GroupId { get; set; }
        public string Content { get; set; }
        public string Hint { get; set; }
        public string SelectedLabel { get; set; }
        public List<AttemptOptionDto> Options { get; set; } = new();
    }

    public class AttemptPassageDto
    {
        public int Id { get; set; }
        public string RangeLabel { get; set; }
        public string PassageText { get; set; }
    }

    public class AttemptDto
    {
        public int AttemptId { get; set; }
        public int ExamId { get; set; }
        public string ExamTitle { get; set; }
        public bool IsSubmitted { get; set; }
        public int RemainingSeconds { get; set; }
        public int DurationMinutes { get; set; }
        public List<AttemptPassageDto> Passages { get; set; } = new();
        public List<AttemptQuestionDto> Questions { get; set; } = new();
    }

    public class SaveAnswerInput
    {
        public int AttemptId { get; set; }
        public int QuestionId { get; set; }
        /// <summary>Nhãn gốc A–D; null/rỗng = bỏ chọn.</summary>
        public string SelectedLabel { get; set; }
    }

    public class AttemptResultItemDto
    {
        public int Number { get; set; }
        public int Part { get; set; }
        public string SelectedLabel { get; set; }
        public string CorrectLabel { get; set; }
        /// <summary>correct | wrong | skipped</summary>
        public string Status { get; set; }
    }

    public class AttemptResultDto
    {
        public int AttemptId { get; set; }
        public string ExamTitle { get; set; }
        public int Total { get; set; }
        public int CorrectCount { get; set; }
        public int WrongCount { get; set; }
        public int SkippedCount { get; set; }
        public int Score { get; set; }
        public List<AttemptResultItemDto> Items { get; set; } = new();
    }
}
