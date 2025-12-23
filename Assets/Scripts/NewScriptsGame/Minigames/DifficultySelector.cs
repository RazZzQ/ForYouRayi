using UnityEngine;

public static class DifficultySelector
{
    public enum Band { Easy, Medium, Hard }

    // importance: 1..5
    public static Band PickBand(int importance)
    {
        importance = Mathf.Clamp(importance, 1, 5);

        // Probabilidades por importancia:
        // 1: E 70 / M 30 / H 0
        // 2: E 55 / M 40 / H 5
        // 3: E 35 / M 50 / H 15
        // 4: E 15 / M 55 / H 30
        // 5: E 5  / M 45 / H 50

        int e = 70, m = 30, h = 0;

        switch (importance)
        {
            case 1: e = 70; m = 30; h = 0; break;
            case 2: e = 55; m = 40; h = 5; break;
            case 3: e = 35; m = 50; h = 15; break;
            case 4: e = 15; m = 55; h = 30; break;
            case 5: e = 5;  m = 45; h = 50; break;
        }

        int roll = Random.Range(0, 100);
        if (roll < e) return Band.Easy;
        if (roll < e + m) return Band.Medium;
        return Band.Hard;
    }

    public static int PickDifficulty10(Band band)
    {
        // 1–3 fácil, 4–7 medio, 8–10 difícil
        return band switch
        {
            Band.Easy => Random.Range(1, 4),
            Band.Medium => Random.Range(4, 8),
            _ => Random.Range(8, 11),
        };
    }
}
