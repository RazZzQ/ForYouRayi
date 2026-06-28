using System;
using UnityEngine;

[Serializable]
public class MiniGameContext
{
    public string contextTag;     // "portal_piece", "world2_memory", etc.
    public int difficulty = 1;    // 1..n
    public Transform player;      // opcional
    public string targetId;       // id de pieza u objetivo
    public int stepIndex;
    public int stepCount = 1;
}
