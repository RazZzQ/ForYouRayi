using UnityEngine;

public enum ObjectiveType
{
    Collect,        // juntar X de un itemId
    Interact,       // interactuar con un targetId
    CompletePuzzle,  // puzzleId completado
    ReachZone,
    Kill,
    WaitSeconds
}

[System.Serializable]
public class ObjectiveDefinition
{
    public ObjectiveType type;

    [Header("UI")]
    public string label; // texto que verá el jugador
    public bool optional;
    public bool hiddenUntilStarted;  // no se muestra hasta que avance/active
    public bool hiddenUntilCompleted; // si quieres “sorpresa”

    [Header("Keys")]
    public string key;   // itemId / targetId / puzzleId / zoneId / enemyId...

    [Header("Amount")]
    public int required = 1;
}
