using UnityEngine;

public enum DialogueTokenType { Text, Tag }

public class DialogueToken
{
    public DialogueTokenType type;
    public string value;

    private DialogueToken(DialogueTokenType t, string v) { type = t; value = v; }

    public static DialogueToken Text(string v) => new DialogueToken(DialogueTokenType.Text, v);
    public static DialogueToken Tag(string v) => new DialogueToken(DialogueTokenType.Tag, v);
}
