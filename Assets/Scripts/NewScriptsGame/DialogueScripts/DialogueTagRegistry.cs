using System;
using System.Collections.Generic;
using UnityEngine;

public enum DialogueTagAction
{
    Wait,
    Speed,
    Quest,
    Sfx,
    Vfx,
    CameraShake,
    SetView,      // ui/world
    NameOverride, // cambia nombre temporal
}

[Serializable]
public class DialogueTagMapping
{
    public string tag;               // ej: "wait"
    public DialogueTagAction action; // ej: Wait
}
public class DialogueTagRegistry : MonoBehaviour
{
    [Header("Tag mappings (editables)")]
    public List<DialogueTagMapping> mappings = new()
    {
        new DialogueTagMapping{ tag="wait", action=DialogueTagAction.Wait },
        new DialogueTagMapping{ tag="speed", action=DialogueTagAction.Speed },
        new DialogueTagMapping{ tag="quest", action=DialogueTagAction.Quest },
        new DialogueTagMapping{ tag="sfx", action=DialogueTagAction.Sfx },
        new DialogueTagMapping{ tag="vfx", action=DialogueTagAction.Vfx },
        new DialogueTagMapping{ tag="shake", action=DialogueTagAction.CameraShake },
        new DialogueTagMapping{ tag="view", action=DialogueTagAction.SetView },
        new DialogueTagMapping{ tag="name", action=DialogueTagAction.NameOverride },
    };

    private Dictionary<string, DialogueTagAction> dict;

    public bool TryGet(string tag, out DialogueTagAction action)
    {
        if (dict == null) Build();
        return dict.TryGetValue(tag.ToLowerInvariant(), out action);
    }

    private void Build()
    {
        dict = new Dictionary<string, DialogueTagAction>(StringComparer.OrdinalIgnoreCase);
        foreach (var m in mappings)
        {
            if (string.IsNullOrWhiteSpace(m.tag)) continue;
            dict[m.tag.Trim()] = m.action;
        }
    }
}
