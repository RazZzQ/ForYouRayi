using UnityEngine;

public enum DialogueNotifyType
{
    None,
    QuestInteract,
    QuestPuzzleCompleted,
    QuestCollect
}

[System.Serializable]
public class DialogueLine
{
    [Header("Speaker")]
    public string speakerName = "???";
    public bool isPlayer;

    [Header("Text")]
    [TextArea(2, 6)] public string text;

    [Header("Where to show")]
    public bool showInWorld; // true = 3D world bubble, false = UI box

    [Header("Flow")]
    public float autoAdvanceTime = 0f; // 0 = manual

    [Header("Quest Notify (optional)")]
    public DialogueNotifyType notifyType = DialogueNotifyType.None;
    public string notifyKey;      // ejemplo: "npc_guide" / "puzzle_01" / "portal_piece"
    public int notifyAmount = 1;  // solo para Collect
}
