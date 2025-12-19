using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class DialogueTagParser
{
    private static readonly Regex tagRegex = new(@"<([^<>]+)>");

    public static List<DialogueToken> Parse(string raw)
    {
        var tokens = new List<DialogueToken>();
        int lastIndex = 0;

        foreach (Match m in tagRegex.Matches(raw))
        {
            if (m.Index > lastIndex)
            {
                tokens.Add(DialogueToken.Text(
                    raw.Substring(lastIndex, m.Index - lastIndex)
                ));
            }

            tokens.Add(DialogueToken.Tag(m.Groups[1].Value));
            lastIndex = m.Index + m.Length;
        }

        if (lastIndex < raw.Length)
        {
            tokens.Add(DialogueToken.Text(
                raw.Substring(lastIndex)
            ));
        }

        return tokens;
    }
}