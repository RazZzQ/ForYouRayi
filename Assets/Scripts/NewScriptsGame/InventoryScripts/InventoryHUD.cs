using UnityEngine;
using TMPro;

public class InventoryHUD : MonoBehaviour
{
    public ItemDatabase database;
    public string portalPiecePrefix = "portal_piece";
    public int totalPieces = 8;

    public TMP_Text counterText;

    private void Start()
    {
        InventorySystem.I.OnInventoryChanged += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        int count = 0;
        foreach (var kv in InventorySystem.I.GetAll())
        {
            if (kv.Key.StartsWith(portalPiecePrefix))
                count += kv.Value;
        }

        counterText.text = $"Fragmentos del Portal: {count} / {totalPieces}";
    }
}
