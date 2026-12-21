using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.UI;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using TOEIC.Authorization;

namespace TOEIC.Exams.Import
{
    /*
     * ĐỊNH DẠNG FILE WORD (.docx) — mỗi thẻ [2380601574_TAG] nằm đầu một đoạn (paragraph):
     *
     *   [2380601574_EXAM]TOEIC Reading - Test 3
     *   [2380601574_DURATION]75
     *   [2380601574_PART]5
     *   [2380601574_QUESTION]101. York Development Corporation marked the ------- of ...
     *   [2380601574_A]opens   ... [2380601574_D]openly
     *   [2380601574_ANSWER]B
     *   [2380601574_HINT]...                                (tùy chọn)
     *   [2380601574_SHUFFLE_Q]YES / [2380601574_SHUFFLE_A]NO
     *   [2380601574_PART]6
     *   [2380601574_GROUP]131-134
     *   [2380601574_PASSAGE]Đoạn văn 1   (mỗi thẻ PASSAGE là một đoạn của bài đọc)
     *   [2380601574_QUESTION]131.        (câu Part 6 có thể chỉ có số)
     *   ...
     *   [2380601574_END_GROUP]
     *   [2380601574_END_EXAM]
     *
     * Đoạn không có thẻ được nối vào trường ngay trước nó (nội dung câu, đáp án, gợi ý, đoạn văn).
     */

    public class ImportIssue
    {
        public int Line { get; set; }
        public string Message { get; set; }
    }

    public class ImportCheckResult
    {
        public bool IsValid => Errors.Count == 0;
        public string Title { get; set; }
        public int Part5Count { get; set; }
        public int Part6Count { get; set; }
        public int Part7Count { get; set; }
        public int TotalCount => Part5Count + Part6Count + Part7Count;
        public List<ImportIssue> Errors { get; set; } = new();
        public int? SavedExamId { get; set; }
    }

    [RemoteService(IsEnabled = false)]
    public interface IExamImportService : IApplicationService
    {
        /// <summary>Đọc và kiểm tra file. Nếu save = true và file hợp lệ thì lưu thành đề nháp.</summary>
        Task<ImportCheckResult> ImportAsync(Stream docx, string fileName, bool save);
    }

    [AbpAuthorize(PermissionNames.Pages_Exams)]
    public class ExamImportService : TOEICAppServiceBase, IExamImportService
    {
        private readonly IRepository<Exam> _examRepository;

        public ExamImportService(IRepository<Exam> examRepository)
        {
            _examRepository = examRepository;
        }

        public async Task<ImportCheckResult> ImportAsync(Stream docx, string fileName, bool save)
        {
            List<string> lines;
            try
            {
                lines = ReadParagraphs(docx);
            }
            catch (Exception ex) when (ex is not UserFriendlyException)
            {
                throw new UserFriendlyException("Không đọc được file. Vui lòng kiểm tra lại đây có phải file .docx hợp lệ không.");
            }

            var parsed = Parse(lines, Path.GetFileNameWithoutExtension(fileName ?? "De_thi"));
            var result = parsed.Result;

            if (save && result.IsValid)
            {
                var exam = new Exam { Title = result.Title, DurationMinutes = parsed.DurationMinutes, IsPublished = false };
                var sort = 0;
                foreach (var g in parsed.Groups)
                {
                    g.Entity = new QuestionGroup
                    {
                        Part = g.Part,
                        RangeLabel = g.Range,
                        PassageText = g.Text.Trim(),
                        SortOrder = ++sort
                    };
                    exam.Groups.Add(g.Entity);
                }

                foreach (var q in parsed.Questions.OrderBy(q => q.Number))
                {
                    var question = new Question
                    {
                        Group = q.Group?.Entity,
                        Part = q.Part,
                        Number = q.Number,
                        Content = q.Content.Trim(),
                        CorrectAnswer = q.Answer,
                        Hint = q.Hint?.Trim(),
                        ShuffleQuestion = q.ShuffleQuestion,
                        ShuffleAnswers = q.ShuffleAnswers
                    };
                    foreach (var label in AttemptLayout.Labels)
                    {
                        question.Options.Add(new QuestionOption { Label = label, Content = q.Options[label].Trim() });
                    }
                    exam.Questions.Add(question);
                }

                result.SavedExamId = await _examRepository.InsertAndGetIdAsync(exam);
            }

            return result;
        }

        // ------------------------------------------------------------------

        private static List<string> ReadParagraphs(Stream docx)
        {
            using var doc = WordprocessingDocument.Open(docx, false);
            var body = doc.MainDocumentPart?.Document?.Body
                       ?? throw new UserFriendlyException("File Word không có nội dung.");
            return body.Descendants<Paragraph>()
                .Select(p => string.Concat(p.Descendants<Text>().Select(t => t.Text)))
                .ToList();
        }

        private class ParsedGroup
        {
            public int Part;
            public string Range;
            public string Text = "";
            public QuestionGroup Entity;
        }

        private class ParsedQuestion
        {
            public int Line;
            public int Part;
            public int Number;
            public string Content = "";
            public Dictionary<string, string> Options = new();
            public string Answer;
            public string Hint;
            public bool ShuffleQuestion;
            public bool ShuffleAnswers;
            public ParsedGroup Group;
        }

        private class ParseOutput
        {
            public ImportCheckResult Result = new();
            public List<ParsedGroup> Groups = new();
            public List<ParsedQuestion> Questions = new();
            public int DurationMinutes = 75;
        }

        private const string StudentCode = "2380601574";

        // Thẻ đúng định dạng: [2380601574_TAG] nội dung
        private static readonly Regex TagRegex = new(@"^\s*\[" + StudentCode + @"_(?<tag>[A-Za-z_]+)\]\s*(?<rest>.*)$");

        // Trông giống thẻ nhưng sai tiền tố, vd. [PART 5], [Q 101], [123_EXAM]
        private static readonly Regex WrongTagRegex = new(@"^\s*\[(?:\d+_)?[A-Z][A-Z_]*(?:\s[^\]]*)?\]");

        private static readonly Regex QuestionNumberRegex = new(@"^(?<num>\d+)\s*[.):]?\s*(?<content>.*)$", RegexOptions.Singleline);

        private static ParseOutput Parse(List<string> lines, string defaultTitle)
        {
            var output = new ParseOutput();
            var errors = output.Result.Errors;
            int? part = null;
            ParsedGroup group = null;
            int groupLine = 0;
            ParsedQuestion question = null;
            Action<string> append = null; // nơi nối các dòng không có thẻ
            string title = null;
            var ended = false;

            void Err(int line, string msg) => errors.Add(new ImportIssue { Line = line, Message = msg });

            for (var i = 0; i < lines.Count && !ended; i++)
            {
                var lineNo = i + 1;
                var text = lines[i];
                if (string.IsNullOrWhiteSpace(text)) continue;

                var m = TagRegex.Match(text);
                if (!m.Success)
                {
                    if (WrongTagRegex.IsMatch(text))
                        Err(lineNo, $"Thẻ sai định dạng: \"{Shorten(text)}\" (cần dạng [{StudentCode}_TÊN_THẺ])");
                    else if (append != null) append("\n" + text.Trim());
                    else Err(lineNo, $"Nội dung không thuộc thẻ nào: \"{Shorten(text)}\"");
                    continue;
                }

                var tag = m.Groups["tag"].Value.ToUpperInvariant();
                var rest = m.Groups["rest"].Value.Trim();

                switch (tag)
                {
                    case "EXAM":
                        title = rest;
                        append = s => title += s;
                        break;

                    case "DURATION":
                        if (int.TryParse(rest, out var minutes) && minutes is > 0 and <= 300) output.DurationMinutes = minutes;
                        else Err(lineNo, $"Thẻ DURATION không hợp lệ: \"{rest}\" (số phút từ 1 đến 300)");
                        append = null;
                        break;

                    case "PART":
                        if (group != null) Err(groupLine, $"Nhóm {group.Range} thiếu thẻ END_GROUP");
                        if (int.TryParse(rest, out var p) && p is >= 5 and <= 7) part = p;
                        else Err(lineNo, $"Thẻ PART không hợp lệ: \"{rest}\" (chỉ nhận 5, 6, 7)");
                        group = null;
                        question = null;
                        append = null;
                        break;

                    case "GROUP":
                        if (group != null) Err(groupLine, $"Nhóm {group.Range} thiếu thẻ END_GROUP");
                        if (part is null or 5) Err(lineNo, "Thẻ GROUP chỉ dùng cho Part 6 hoặc Part 7");
                        group = new ParsedGroup { Part = part ?? 6, Range = rest };
                        groupLine = lineNo;
                        output.Groups.Add(group);
                        question = null;
                        append = null;
                        break;

                    case "PASSAGE":
                        if (group == null) { Err(lineNo, "Thẻ PASSAGE phải nằm trong GROUP … END_GROUP"); append = null; break; }
                        var g = group;
                        g.Text += (g.Text.Length > 0 ? "\n" : "") + rest;
                        append = s => g.Text += s;
                        break;

                    case "END_GROUP":
                        if (group == null) Err(lineNo, "Thẻ END_GROUP không có GROUP mở trước đó");
                        group = null;
                        question = null;
                        append = null;
                        break;

                    case "QUESTION":
                        var qm = QuestionNumberRegex.Match(rest);
                        if (!qm.Success)
                        {
                            Err(lineNo, $"Thẻ QUESTION phải bắt đầu bằng số câu, vd. \"101. …\": \"{Shorten(rest)}\"");
                            question = null;
                            append = null;
                            break;
                        }
                        var number = int.Parse(qm.Groups["num"].Value);
                        if (part == null) Err(lineNo, $"Câu {number} chưa khai báo thẻ PART");
                        if (part is 6 or 7 && group == null) Err(lineNo, $"Câu {number} (Part {part}) phải nằm trong GROUP … END_GROUP");
                        question = new ParsedQuestion
                        {
                            Line = lineNo,
                            Part = part ?? 5,
                            Number = number,
                            Content = qm.Groups["content"].Value.Trim(),
                            Group = part == 5 ? null : group
                        };
                        output.Questions.Add(question);
                        var q = question;
                        append = s => q.Content += s;
                        break;

                    case "A":
                    case "B":
                    case "C":
                    case "D":
                        if (question == null) { Err(lineNo, $"Thẻ {tag} nằm ngoài câu hỏi"); append = null; break; }
                        var cq = question;
                        cq.Options[tag] = rest;
                        append = s => cq.Options[tag] += s;
                        break;

                    case "ANSWER":
                        if (question == null) { Err(lineNo, "Thẻ ANSWER nằm ngoài câu hỏi"); break; }
                        var ans = rest.ToUpperInvariant();
                        if (!AttemptLayout.Labels.Contains(ans)) Err(lineNo, $"Câu {question.Number}: thẻ ANSWER phải là A, B, C hoặc D");
                        else question.Answer = ans;
                        append = null;
                        break;

                    case "HINT":
                        if (question == null) { Err(lineNo, "Thẻ HINT nằm ngoài câu hỏi"); break; }
                        var hq = question;
                        hq.Hint = rest;
                        append = s => hq.Hint += s;
                        break;

                    case "SHUFFLE_Q":
                    case "SHUFFLE_A":
                        append = null;
                        if (question == null) { Err(lineNo, $"Thẻ {tag} nằm ngoài câu hỏi"); break; }
                        var flag = ParseYesNo(rest);
                        if (flag == null) { Err(lineNo, $"Câu {question.Number}: thẻ {tag} phải là YES hoặc NO"); break; }
                        if (tag == "SHUFFLE_Q") question.ShuffleQuestion = flag.Value;
                        else question.ShuffleAnswers = flag.Value;
                        break;

                    case "END_EXAM":
                        if (group != null) Err(groupLine, $"Nhóm {group.Range} thiếu thẻ END_GROUP");
                        ended = true;
                        break;

                    default:
                        Err(lineNo, $"Thẻ không được hỗ trợ: [{StudentCode}_{m.Groups["tag"].Value}]");
                        break;
                }
            }

            if (title == null) Err(1, $"Thiếu thẻ [{StudentCode}_EXAM] (tên đề)");
            if (!ended) Err(lines.Count, $"Thiếu thẻ [{StudentCode}_END_EXAM] ở cuối đề");

            // ---- Kiểm tra từng câu ----
            foreach (var q in output.Questions)
            {
                if (string.IsNullOrWhiteSpace(q.Content) && q.Part == 5)
                    Err(q.Line, $"Câu {q.Number} thiếu nội dung câu hỏi");
                if (q.Answer == null)
                    Err(q.Line, $"Câu {q.Number} thiếu thẻ ANSWER");
                var missing = AttemptLayout.Labels.Where(l => !q.Options.ContainsKey(l) || string.IsNullOrWhiteSpace(q.Options[l])).ToList();
                if (missing.Any())
                    Err(q.Line, $"Câu {q.Number} thiếu đáp án {string.Join(", ", missing)}");
            }

            // Trùng số câu
            foreach (var dup in output.Questions.GroupBy(q => q.Number).Where(g => g.Count() > 1))
            {
                Err(dup.Skip(1).First().Line, $"Câu {dup.Key}: bị trùng số thứ tự");
            }

            // Trùng nội dung — câu Part 7 chỉ so trong cùng một nhóm, vì các bài đọc khác nhau
            // hay dùng chung câu hỏi như "What is the purpose of the e-mail?"
            var seen = new Dictionary<(ParsedGroup, string), ParsedQuestion>();
            foreach (var q in output.Questions.Where(q => !string.IsNullOrWhiteSpace(q.Content)))
            {
                var text = Regex.Replace(q.Content.ToLowerInvariant(), @"\s+", " ").Trim();
                if (q.Part == 6 || text.Length < 15) continue; // câu Part 6 thường có nội dung chung
                var key = (q.Group, text);
                if (seen.TryGetValue(key, out var first))
                    Err(q.Line, $"Câu {q.Number}: trùng nội dung với câu {first.Number}");
                else
                    seen[key] = q;
            }

            // Số thứ tự liên tục
            var ordered = output.Questions.Select(q => q).OrderBy(q => q.Line).ToList();
            for (var k = 1; k < ordered.Count; k++)
            {
                if (ordered[k].Number != ordered[k - 1].Number + 1)
                    Err(ordered[k].Line, $"Số thứ tự câu không liên tục ({ordered[k - 1].Number} → {ordered[k].Number})");
            }

            if (output.Questions.Count == 0)
                Err(1, $"Không tìm thấy câu hỏi nào (thẻ [{StudentCode}_QUESTION]).");

            output.Result.Title = string.IsNullOrWhiteSpace(title) ? defaultTitle : title;
            output.Result.Part5Count = output.Questions.Count(q => q.Part == 5);
            output.Result.Part6Count = output.Questions.Count(q => q.Part == 6);
            output.Result.Part7Count = output.Questions.Count(q => q.Part == 7);
            output.Result.Errors = errors.OrderBy(e => e.Line).ToList();
            return output;
        }

        private static bool? ParseYesNo(string s) => s.Trim().ToUpperInvariant() switch
        {
            "YES" or "Y" or "TRUE" or "1" => true,
            "NO" or "N" or "FALSE" or "0" => false,
            _ => null
        };

        private static string Shorten(string s) => s.Length <= 40 ? s.Trim() : s.Trim()[..40] + "…";
    }
}
