using UnityEngine;

[CreateAssetMenu(fileName = "MiniGame", menuName = "MiniGame/MiniGameDefinition")]
public class MiniGameDefinition : ScriptableObject
{
    [Header("ID")]
    public string id;

    [Header("Display")]
    public string displayName;
    [TextArea(2,6)]
    public string howToPlay;

    [Header("Prefab (debe tener un componente que implemente IMiniGame)")]
    public GameObject miniGamePrefab;

    [Header("Selection")]
    [Min(0f)] public float weight = 1f;
    public string[] tags; // ejemplo: "portal_piece", "world2"
    [Range(1,10)] public int minDifficulty = 1;
    [Range(1,10)] public int maxDifficulty = 10;
}
