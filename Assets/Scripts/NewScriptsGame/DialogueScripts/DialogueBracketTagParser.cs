using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class DialogueBracketTagParser
{
     // Captura [[ ... ]]
    private static readonly Regex rx = new Regex(@"\[\[([^\[\]]+)\]\]");

    public static List<DialogueToken> Parse(string raw)
    {
        var tokens = new List<DialogueToken>();
        int last = 0;

        foreach (Match m in rx.Matches(raw))
        {
            if (m.Index > last)
                tokens.Add(DialogueToken.Text(raw.Substring(last, m.Index - last)));

            tokens.Add(DialogueToken.Tag(m.Groups[1].Value));
            last = m.Index + m.Length;
        }

        if (last < raw.Length)
            tokens.Add(DialogueToken.Text(raw.Substring(last)));

        return tokens;
    }

    public static string StripTags(string raw)
    {
        return rx.Replace(raw, "");
    }
}
