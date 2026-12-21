using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;

namespace TOEIC.Web.Views;

public static class ExamViewHelper
{
    public static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public static string PartTitle(int part) => part switch
    {
        5 => "Part 5: Hoàn thành câu",
        6 => "Part 6: Hoàn thành đoạn văn",
        7 => "Part 7: Đọc hiểu đoạn văn",
        _ => "Part " + part
    };

    /// <summary>"131-134" -> "Câu 131 – 134"</summary>
    public static string RangeText(string range)
    {
        if (string.IsNullOrWhiteSpace(range)) return "";
        var parts = range.Split('-', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2 ? $"Câu {parts[0]} – {parts[1]}" : $"Câu {range}";
    }

    /// <summary>Hiển thị đoạn văn: tách đoạn, in đậm "To:/From:/Subject:" và tô đậm vị trí [131].</summary>
    public static IHtmlContent Passage(string text, string pClass = "font-body text-body-lg text-on-surface")
    {
        if (string.IsNullOrEmpty(text)) return HtmlString.Empty;
        var blocks = Regex.Split(text.Replace("\r\n", "\n"), @"\n\s*\n");
        var html = string.Concat(blocks.Select(block =>
        {
            var lines = block.Split('\n').Select(line =>
            {
                var safe = WebUtility.HtmlEncode(line);
                return Regex.Replace(safe, @"^(To|From|Subject|Date|Re|Cc):", "<strong class=\"font-semibold\">$1:</strong>", RegexOptions.IgnoreCase);
            });
            var inner = Regex.Replace(string.Join("<br>", lines), @"\[(\d{3})\]", "<strong>[$1]</strong>");
            return $"<p class=\"{pClass}\">{inner}</p>";
        }));
        return new HtmlString(html);
    }

    public static string Shorten(string s, int max)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        s = Regex.Replace(s, @"\s+", " ").Trim();
        return s.Length <= max ? s : s[..max].TrimEnd() + "…";
    }
}
