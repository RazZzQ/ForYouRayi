using UnityEngine;
using System.Collections.Generic;

public class PortalPieceId : MonoBehaviour
{
    public string itemId;

    [Header("Unlock Sequence")]
    [Tooltip("Vacio conserva el comportamiento actual de un solo minijuego aleatorio.")]
    public List<PieceUnlockStep> unlockSequence = new();
    public float delayBetweenSteps = 0.45f;
    public bool keepCompletedStepsAfterFailure = true;
}
