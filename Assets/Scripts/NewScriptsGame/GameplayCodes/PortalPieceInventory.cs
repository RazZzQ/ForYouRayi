using UnityEngine;
using System.Collections.Generic;

public class PortalPieceInventory : MonoBehaviour
{
    public int totalPiecesNeeded = 5;

    private HashSet<string> collected = new();

    public int Count => collected.Count;
    public bool HasAllPieces => Count >= totalPiecesNeeded;

    public void Collect(string pieceId)
    {
        collected.Add(pieceId);
    }

    public bool Has(string pieceId) => collected.Contains(pieceId);

}
