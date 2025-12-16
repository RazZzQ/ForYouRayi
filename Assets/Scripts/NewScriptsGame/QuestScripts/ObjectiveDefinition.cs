using UnityEngine;

public enum ObjectiveType
{
    Collect,        // juntar X de un itemId
    Interact,       // interactuar con un targetId
    CompletePuzzle  // puzzleId completado
}

[System.Serializable]
public class ObjectiveDefinition
{
    public ObjectiveType type;

    [Header("UI")]
    public string label; // texto que verá el jugador

    [Header("Keys")]
    public string key;   // itemId / targetId / puzzleId

    [Header("Amount")]
    public int required = 1;
}
