using System;
using System.Collections.Generic;
using System.Linq;

namespace TOEIC.Exams
{
    public static class ExamScoring
    {
        public const int MaxReadingScore = 495;

        /// <summary>
        /// Quy đổi số câu đúng sang thang điểm Reading 5–495 (tuyến tính, làm tròn bội số 5).
        /// Đây là quy đổi gần đúng, không phải bảng quy đổi chính thức của ETS.
        /// </summary>
        public static int ToReadingScore(int correct, int total)
        {
            if (total <= 0) return 0;
            var raw = (double)correct / total * MaxReadingScore;
            var rounded = (int)Math.Round(raw / 5.0) * 5;
            return Math.Clamp(rounded, 5, MaxReadingScore);
        }
    }

    /// <summary>
    /// Một câu hỏi trong bài làm, sau khi đã hoán vị (nếu được phép).
    /// </summary>
    public class AttemptQuestionSlot
    {
        public Question Question { get; set; }

        /// <summary>Số câu hiển thị cho sinh viên (101..200).</summary>
        public int DisplayNumber { get; set; }

        /// <summary>Thứ tự đáp án hiển thị: phần tử i là đáp án gốc được hiện ở vị trí A/B/C/D thứ i.</summary>
        public List<QuestionOption> OrderedOptions { get; set; }

        public string ToDisplayLabel(string originalLabel)
        {
            if (string.IsNullOrEmpty(originalLabel)) return null;
            var index = OrderedOptions.FindIndex(o => o.Label == originalLabel);
            return index < 0 ? originalLabel : AttemptLayout.Labels[index];
        }
    }

    /// <summary>
    /// Sinh bố cục bài làm cố định theo AttemptId (mỗi lần mở lại vẫn ra cùng thứ tự).
    /// - Hoán vị câu: chỉ áp dụng cho Part 5 (câu đơn) có ShuffleQuestion = true; các câu đổi chỗ cho nhau.
    /// - Hoán vị đáp án: áp dụng cho câu có ShuffleAnswers = true.
    /// </summary>
    public static class AttemptLayout
    {
        public static readonly string[] Labels = { "A", "B", "C", "D" };

        public static List<AttemptQuestionSlot> Build(int attemptId, IEnumerable<Question> questions)
        {
            var ordered = questions.OrderBy(q => q.Number).ToList();
            var result = ordered.Select(q => new AttemptQuestionSlot
            {
                Question = q,
                DisplayNumber = q.Number,
                OrderedOptions = q.Options.OrderBy(o => o.Label).ToList()
            }).ToList();

            // Hoán vị câu Part 5
            var shuffleIdx = result
                .Select((s, i) => (s, i))
                .Where(x => x.s.Question.Part == 5 && x.s.Question.GroupId == null && x.s.Question.ShuffleQuestion)
                .Select(x => x.i)
                .ToList();
            if (shuffleIdx.Count > 1)
            {
                var picked = shuffleIdx.Select(i => result[i].Question).ToList();
                Shuffle(picked, new Lcg(attemptId * 7919 + 17));
                for (var k = 0; k < shuffleIdx.Count; k++)
                {
                    var slot = result[shuffleIdx[k]];
                    var q = picked[k];
                    result[shuffleIdx[k]] = new AttemptQuestionSlot
                    {
                        Question = q,
                        DisplayNumber = slot.DisplayNumber,
                        OrderedOptions = q.Options.OrderBy(o => o.Label).ToList()
                    };
                }
            }

            // Hoán vị đáp án
            foreach (var slot in result.Where(s => s.Question.ShuffleAnswers))
            {
                Shuffle(slot.OrderedOptions, new Lcg(attemptId * 104729 + slot.Question.Id));
            }

            return result;
        }

        private static void Shuffle<T>(IList<T> list, Lcg rng)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        /// <summary>Bộ sinh số giả ngẫu nhiên đơn giản, cố định giữa các phiên bản .NET.</summary>
        private sealed class Lcg
        {
            private ulong _state;
            public Lcg(long seed) { _state = (ulong)seed ^ 0x5DEECE66DUL; }
            public int Next(int maxExclusive)
            {
                _state = _state * 6364136223846793005UL + 1442695040888963407UL;
                return (int)((_state >> 33) % (ulong)maxExclusive);
            }
        }
    }
}
