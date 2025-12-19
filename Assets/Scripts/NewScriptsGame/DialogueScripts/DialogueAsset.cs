using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "DialogueAsset", menuName = "Dialogue/DialogueAsset")]
public class DialogueAsset : ScriptableObject
{
    public string dialogueId;

    [Header("Behavior")]
    public bool lockPlayerControl = true;
    public bool canSkip = true;

    [Header("HELP / How to write")]
    [TextArea(8, 20)]
    public string help = 
    @"SINTAXIS DE TAGS (no chocan con TMP):
    - Usa [[...]] para tags del sistema.
    - Puedes usar <color>, <b>, etc. de TextMeshPro normal.

    TAGS DISPONIBLES (por defecto):
    - [[wait=0.3]]  -> pausa en segundos
    - [[speed=0.02]] -> cambia velocidad del typewriter (delay por letra)
    - [[sfx=click]]  -> reproduce sonido por ID (TagLibrary)
    - [[vfx=spark]]  -> instancia VFX por ID (TagLibrary)
    - [[shake=0.4]]  -> placeholder de sacudida (se conecta luego)

    MISIONES (recomendado por inspector, no por tags):
    - Usa notifyType/notifyKey en la línea:
    QuestInteract: npc_guide
    QuestPuzzleCompleted: puzzle_01
    QuestCollect: portal_piece (notifyAmount=2)

    VISTAS:
    - showInWorld = true  -> burbuja 3D (sigue al headAnchor del NPC)
    - showInWorld = false -> panel UI

    INPUT:
    - La acción AdvanceDialogue (E o Click) hace:
    1) si está escribiendo -> completa la línea
    2) si ya terminó -> avanza a la siguiente línea
    ";

    [Header("Lines")]
    public List<DialogueLine> lines = new();
}
