using System;
using System.Collections.Generic;
using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;

namespace TOEIC.Exams
{
    public class Exam : FullAuditedEntity<int>
    {
        public string Title { get; set; }
        public int DurationMinutes { get; set; } = 75;
        public bool IsPublished { get; set; }
        public DateTime? PublishedTime { get; set; }
        public List<QuestionGroup> Groups { get; set; } = new();
        public List<Question> Questions { get; set; } = new();
    }

    public class QuestionGroup : Entity<int>
    {
        public int ExamId { get; set; }
        public int Part { get; set; }
        public string RangeLabel { get; set; }   // "131-134"
        public string PassageText { get; set; }
        public int SortOrder { get; set; }
    }

    public class Question : Entity<int>
    {
        public int ExamId { get; set; }
        public int? GroupId { get; set; }        // null = Part 5
        public QuestionGroup Group { get; set; }
        public int Part { get; set; }
        public int Number { get; set; }
        public string Content { get; set; }
        public string CorrectAnswer { get; set; } // "A".."D"
        public string Hint { get; set; }
        public bool ShuffleQuestion { get; set; }
        public bool ShuffleAnswers { get; set; }
        public List<QuestionOption> Options { get; set; } = new();
    }

    public class QuestionOption : Entity<int>
    {
        public int QuestionId { get; set; }
        public string Label { get; set; }        // "A".."D"
        public string Content { get; set; }
    }

    public class ExamAttempt : CreationAuditedEntity<int>
    {
        public int ExamId { get; set; }
        public Exam Exam { get; set; }
        public long UserId { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? SubmitTime { get; set; }
        public int CorrectCount { get; set; }
        public int WrongCount { get; set; }
        public int SkippedCount { get; set; }
        public List<AttemptAnswer> Answers { get; set; } = new();
    }

    public class AttemptAnswer : Entity<int>
    {
        public int AttemptId { get; set; }
        public int QuestionId { get; set; }
        public Question Question { get; set; }
        public string SelectedLabel { get; set; } // null = bỏ qua
        public bool IsCorrect { get; set; }
    }
}