using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Quest", menuName = "Scriptable Objects/QuestDefinition")]
public class QuestDefinition : ScriptableObject
{
    public string questId;
    public string title;
    [TextArea] public string description;

    public List<ObjectiveDefinition> objectives = new();
}
