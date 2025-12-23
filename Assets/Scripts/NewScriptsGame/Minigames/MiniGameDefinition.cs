using UnityEngine;
public enum DifficultyBand { Easy, Medium, Hard }

[CreateAssetMenu(fileName = "MiniGame", menuName = "MiniGame/MiniGameDefinition")]
public class MiniGameDefinition : ScriptableObject
{
    [Header("ID")]
    public string id;

    [Header("Difficulty Range (1-10)")]
    [Range(1,10)] public int minDifficulty = 1;
    [Range(1,10)] public int maxDifficulty = 10;
    
    [Header("Display")]
    public string displayName;
    [TextArea(2,6)]
    public string howToPlayBase;

    [TextArea(2, 6)]
    public string howToPlayEasy;

    [TextArea(2, 6)]
    public string howToPlayMedium;

    [TextArea(2, 6)]
    public string howToPlayHard;
    
    [Header("Prefab (debe tener un componente que implemente IMiniGame)")]
    public GameObject miniGamePrefab;
    
    [Header("Tags")]
    public string[] tags; // ejemplo: "portal_piece", "world2"

    [Header("Weight")]
    [Min(1)] public int weight = 1;

    // --- Helpers ---
    public bool SupportsDifficulty(int difficulty)
        => difficulty >= minDifficulty && difficulty <= maxDifficulty;

    public DifficultyBand GetBand(int difficulty)
    {
        if (difficulty <= 3) return DifficultyBand.Easy;
        if (difficulty <= 7) return DifficultyBand.Medium;
        return DifficultyBand.Hard;
    }
    public string GetHowToPlayForDifficulty(int difficulty)
    {
        var band = GetBand(difficulty);

        string extra = band switch
        {
            DifficultyBand.Easy => howToPlayEasy,
            DifficultyBand.Medium => howToPlayMedium,
            DifficultyBand.Hard => howToPlayHard,
            _ => ""
        };

        // Junta bonito (si no hay extra, solo base)
        if (string.IsNullOrWhiteSpace(extra))
            return howToPlayBase;

        return $"{howToPlayBase}\n\n<size=90%><alpha=#CC>{extra}</alpha></size>";
    }
}
