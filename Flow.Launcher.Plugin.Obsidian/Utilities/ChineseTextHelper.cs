using System;
using System.Collections.Concurrent;
using System.Text;
using TinyPinyin;

namespace Flow.Launcher.Plugin.Obsidian.Utilities;

/// <summary>
/// Helpers for Chinese text search: CJK detection, full pinyin / initials conversion,
/// and locating a pinyin query inside the original text. Results are cached so repeated
/// queries over the same text do not re-convert it.
/// </summary>
public static class ChineseTextHelper
{
    private static readonly ConcurrentDictionary<string, string> FullPinyinCache = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, string> InitialsCache = new(StringComparer.Ordinal);

    /// <summary>Whether the text contains any CJK ideograph (incl. Ext A/B and compatibility ideographs).</summary>
    public static bool ContainsChinese(string text)
    {
        foreach (char c in text)
        {
            if (PinyinHelper.IsChinese(c))
                return true;
        }

        return false;
    }

    /// <summary>Whether the query is a pure-letter pinyin input (at least 2 letters).</summary>
    public static bool IsPinyinQuery(string query)
    {
        if (string.IsNullOrEmpty(query) || query.Length < 2)
            return false;

        foreach (char c in query)
        {
            if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')))
                return false;
        }

        return true;
    }

    /// <summary>Convert text to lowercase full pinyin (no separator); non-Chinese chars are kept lowercase.</summary>
    public static string ToFullPinyin(string text) =>
        FullPinyinCache.GetOrAdd(text, static t =>
        {
            StringBuilder result = new(t.Length * 3);
            foreach (char c in t)
            {
                result.Append(PinyinHelper.IsChinese(c)
                    ? PinyinHelper.GetPinyin(c.ToString(), "").ToLowerInvariant()
                    : char.ToLowerInvariant(c).ToString());
            }

            return result.ToString();
        });

    /// <summary>Convert text to lowercase pinyin initials; non-Chinese chars are kept lowercase.</summary>
    public static string ToInitials(string text) =>
        InitialsCache.GetOrAdd(text, static t =>
        {
            StringBuilder result = new(t.Length);
            foreach (char c in t)
            {
                if (PinyinHelper.IsChinese(c))
                {
                    string initials = PinyinHelper.GetPinyinInitials(c.ToString());
                    result.Append(initials.Length > 0 ? char.ToLowerInvariant(initials[0]) : char.ToLowerInvariant(c));
                }
                else
                {
                    result.Append(char.ToLowerInvariant(c));
                }
            }

            return result.ToString();
        });

    /// <summary>
    /// Locate a pinyin query in the original text, returning (start index, matched length) in the
    /// original text, or null when not found. Full pinyin is tried before initials; a non-pinyin
    /// query falls back to a plain case-insensitive substring search.
    /// </summary>
    public static (int Start, int Length)? FindInText(string original, string query)
    {
        if (!IsPinyinQuery(query))
        {
            int index = original.IndexOf(query, StringComparison.CurrentCultureIgnoreCase);
            return index < 0 ? null : (index, query.Length);
        }

        return FindByPinyin(original, query, fullPinyin: true)
            ?? FindByPinyin(original, query, fullPinyin: false);
    }

    private static (int Start, int Length)? FindByPinyin(string original, string query, bool fullPinyin)
    {
        StringBuilder pinyinText = new(original.Length * 3);
        // Map each char in the pinyin string back to its index in the original text.
        int[] sourceIndexMap = new int[original.Length * 3];

        for (int i = 0; i < original.Length; i++)
        {
            char c = original[i];
            string piece = PinyinHelper.IsChinese(c)
                ? (fullPinyin
                    ? PinyinHelper.GetPinyin(c.ToString(), "").ToLowerInvariant()
                    : PinyinHelper.GetPinyinInitials(c.ToString()).ToLowerInvariant())
                : char.ToLowerInvariant(c).ToString();

            foreach (char pinyinChar in piece)
            {
                pinyinText.Append(pinyinChar);
                if (sourceIndexMap.Length <= pinyinText.Length)
                    Array.Resize(ref sourceIndexMap, sourceIndexMap.Length * 2);
                sourceIndexMap[pinyinText.Length - 1] = i;
            }
        }

        string normalizedQuery = query.ToLowerInvariant();
        int matchIndex = pinyinText.ToString().IndexOf(normalizedQuery, StringComparison.Ordinal);
        if (matchIndex < 0 || matchIndex + normalizedQuery.Length > pinyinText.Length)
            return null;

        int start = sourceIndexMap[matchIndex];
        int end = sourceIndexMap[matchIndex + normalizedQuery.Length - 1];
        return (start, end - start + 1);
    }
}
