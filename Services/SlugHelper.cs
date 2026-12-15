using System.Text;
using System.Text.RegularExpressions;

namespace BiSweat.Services;

public static class SlugHelper
{
    public static string ToSlug(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "urun";
        var normalized = text.Trim().ToLowerInvariant()
            .Replace("ç", "c")
            .Replace("ğ", "g")
            .Replace("ı", "i")
            .Replace("ö", "o")
            .Replace("ş", "s")
            .Replace("ü", "u");

        var sb = new StringBuilder();
        foreach (char c in normalized)
        {
            if (char.IsLetterOrDigit(c) || c == ' ' || c == '-')
                sb.Append(c);
        }

        var slug = Regex.Replace(sb.ToString(), @"[\s\-]+", "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? "urun" : slug;
    }
}
