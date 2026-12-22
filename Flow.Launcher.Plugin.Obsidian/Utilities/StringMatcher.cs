using System;

namespace Flow.Launcher.Plugin.Obsidian.Utilities;

public static class StringMatcher
{
    public static int CalculateWordScore(string source, string search)
    {
        StringMatchType stringMatchType = GetMatchType(source, search);

        switch (stringMatchType)
        {
            case StringMatchType.Exact:
                return 100;
            case StringMatchType.ExactCaseInsensitive:
                return 90 + CalculateClosenessBonus(source, search);
            case StringMatchType.Prefix:
                return 80 + CalculateClosenessBonus(source, search);
            case StringMatchType.PrefixCaseInsensitive:
                return 60 + CalculateClosenessBonus(source, search);
            case StringMatchType.PrefixMinusOne:
                return 40 + CalculateClosenessBonus(source, search);
            case StringMatchType.PrefixMinusOneCaseInsensitive:
                return 20 + CalculateClosenessBonus(source, search);
            // CJK substring: below prefix matches, but clearly above unrelated results
            case StringMatchType.CjkSubstring:
                return 50 + CalculateClosenessBonus(source, search);
            // Pinyin matches: full pinyin ranks above initials, prefix above substring
            case StringMatchType.PinyinFullPrefix:
                return 70;
            case StringMatchType.PinyinFullSubstring:
                return 45;
            case StringMatchType.PinyinInitialsPrefix:
                return 60;
            case StringMatchType.PinyinInitialsSubstring:
                return 40;
            case StringMatchType.None:
            default:
                return 0;
        }
    }

    private static int CalculateClosenessBonus(string source, string target)
    {
        int levenshteinDistance = CalculateLevenshteinDistance(source, target);

        int invertedDistance = source.Length - levenshteinDistance;
        return Normalization.NormalizeToInt(invertedDistance, source.Length, 10);
    }

    private static StringMatchType GetMatchType(string source, string target)
    {
        if (source == target)
        {
            return StringMatchType.Exact;
        }

        if (source.StartsWith(target, StringComparison.CurrentCultureIgnoreCase))
        {
            if (source.Equals(target, StringComparison.CurrentCultureIgnoreCase))
            {
                return StringMatchType.ExactCaseInsensitive;
            }

            return source.StartsWith(target)
                ? StringMatchType.Prefix
                : StringMatchType.PrefixCaseInsensitive;
        }

        const int minCharForPrefixMinusOne = 2;
        if (target.Length > minCharForPrefixMinusOne + 1 &&
            source.StartsWith(target[..^1], StringComparison.CurrentCultureIgnoreCase))
        {
            return source.StartsWith(target[..^1])
                ? StringMatchType.PrefixMinusOne
                : StringMatchType.PrefixMinusOneCaseInsensitive;
        }

        // CJK substring match: the original matcher only handled prefixes, so a Chinese
        // word in the middle of a title could never be found.
        if (ChineseTextHelper.ContainsChinese(source) || ChineseTextHelper.ContainsChinese(target))
        {
            if (source.IndexOf(target, StringComparison.CurrentCultureIgnoreCase) >= 0)
            {
                return StringMatchType.CjkSubstring;
            }
        }

        // Pinyin match: full pinyin / initials, prefix ranked above substring
        if (ChineseTextHelper.IsPinyinQuery(target) && ChineseTextHelper.ContainsChinese(source))
        {
            string fullPinyin = ChineseTextHelper.ToFullPinyin(source);
            if (fullPinyin.StartsWith(target, StringComparison.OrdinalIgnoreCase))
            {
                return StringMatchType.PinyinFullPrefix;
            }

            if (fullPinyin.Contains(target, StringComparison.OrdinalIgnoreCase))
            {
                return StringMatchType.PinyinFullSubstring;
            }

            string initials = ChineseTextHelper.ToInitials(source);
            if (initials.StartsWith(target, StringComparison.OrdinalIgnoreCase))
            {
                return StringMatchType.PinyinInitialsPrefix;
            }

            if (initials.Contains(target, StringComparison.OrdinalIgnoreCase))
            {
                return StringMatchType.PinyinInitialsSubstring;
            }
        }

        return StringMatchType.None;
    }

    private static int CalculateLevenshteinDistance(string source, string target)
    {
        if (string.IsNullOrEmpty(source))
        {
            return string.IsNullOrEmpty(target) ? 0 : target.Length;
        }

        if (string.IsNullOrEmpty(target))
        {
            return source.Length;
        }

        if (source.Length > target.Length)
        {
            (source, target) = (target, source);
        }

        int[] previousRow = new int[source.Length + 1];
        int[] currentRow = new int[source.Length + 1];

        for (int i = 0; i <= source.Length; i++)
        {
            previousRow[i] = i;
        }

        for (int j = 1; j <= target.Length; j++)
        {
            currentRow[0] = j;

            for (int i = 1; i <= source.Length; i++)
            {
                int cost = source[i - 1] == target[j - 1] ? 0 : 1;
                currentRow[i] = Math.Min(
                    Math.Min(currentRow[i - 1] + 1, previousRow[i] + 1),
                    previousRow[i - 1] + cost
                );
            }

            (previousRow, currentRow) = (currentRow, previousRow);
        }

        return previousRow[source.Length];
    }

    private enum StringMatchType
    {
        Exact,
        ExactCaseInsensitive,
        Prefix,
        PrefixCaseInsensitive,
        PrefixMinusOne,
        PrefixMinusOneCaseInsensitive,
        CjkSubstring,
        PinyinFullPrefix,
        PinyinFullSubstring,
        PinyinInitialsPrefix,
        PinyinInitialsSubstring,
        None
    }
}
