using System.Text;

namespace Flow.Launcher.Plugin.Obsidian.Models;

public record ContentSearchMatch(int Score, string Line, int MatchIndex, string SearchTerm, int MatchLength = 0)
{
    public readonly int Score = Score;

    // A pinyin query can match multiple Chinese chars, so the matched length in the
    // source differs from the query length.
    private int EffectiveMatchLength => MatchLength > 0 ? MatchLength : SearchTerm.Length;

    public string ExtractMatchedWord()
    {
        string matchedWord = Line.Substring(MatchIndex, EffectiveMatchLength);
        StringBuilder stringBuilder = new(matchedWord);

        int endMatchIndex = MatchIndex + EffectiveMatchLength;
        for (int i = endMatchIndex; i < Line.Length; i++)
        {
            if (char.IsLetterOrDigit(Line[i]))
            {
                stringBuilder.Append(Line[i]);
            }
            else
            {
                break;
            }
        }

        return stringBuilder.ToString();
    }
}
