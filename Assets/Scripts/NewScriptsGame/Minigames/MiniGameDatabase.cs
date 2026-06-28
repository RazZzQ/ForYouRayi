using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[CreateAssetMenu(fileName = "MiniGame", menuName = "MiniGame/MiniGameDatabase")]
public class MiniGameDatabase : ScriptableObject
{
    public List<MiniGameDefinition> games;

    public MiniGameDefinition Get(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || games == null)
            return null;

        return games.Find(game => game != null && game.id == id);
    }

    public List<MiniGameDefinition> Filter(MiniGameContext ctx)
    {
        if (games == null) return new();

        return games.Where(g =>
        {
            if (g == null || g.miniGamePrefab == null) return false;

            bool tagOk = (g.tags == null || g.tags.Length == 0)
                         || (ctx != null && !string.IsNullOrEmpty(ctx.contextTag) && System.Array.Exists(g.tags, t => t == ctx.contextTag));

            bool diffOk = ctx == null || (ctx.difficulty >= g.minDifficulty && ctx.difficulty <= g.maxDifficulty);

            return tagOk && diffOk && g.weight > 0f;
        }).ToList();
    }

    public MiniGameDefinition PickWeightedRandom(List<MiniGameDefinition> list)
    {
        if (list == null || list.Count == 0) return null;

        float total = 0f;
        foreach (var g in list) total += g.weight;

        float r = Random.value * total;
        float acc = 0f;

        foreach (var g in list)
        {
            acc += g.weight;
            if (r <= acc) return g;
        }

        return list[list.Count - 1];
    }
}
