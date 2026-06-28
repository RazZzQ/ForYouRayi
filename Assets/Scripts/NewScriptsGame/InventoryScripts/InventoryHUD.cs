using UnityEngine;
using TMPro;
using DG.Tweening;

public class InventoryHUD : MonoBehaviour
{
    public ItemDatabase database;
    public string portalPiecePrefix = "portalpiece_";
    public string legacyPortalPiecePrefix = "portal_piece";
    public int totalPieces = 6;
    public string counterLabel = "Piezas selladas";

    public TMP_Text counterText;
    [SerializeField] private RectTransform feedbackTarget;
    [SerializeField] private float feedbackPunchScale = 0.08f;
    [SerializeField] private float feedbackDuration = 0.22f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip pieceAddedClip;

    private int lastCount = -1;

    private void Start()
    {
        if (InventorySystem.I == null)
        {
            Debug.LogWarning("InventoryHUD: InventorySystem no está disponible.");
            return;
        }

        InventorySystem.I.OnInventoryChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (InventorySystem.I != null)
            InventorySystem.I.OnInventoryChanged -= Refresh;
    }

    private void Refresh()
    {
        if (InventorySystem.I == null || counterText == null) return;

        int count = 0;
        foreach (var kv in InventorySystem.I.GetAll())
        {
            if (IsPortalPiece(kv.Key))
                count += kv.Value;
        }

        counterText.text = $"{counterLabel}: {count}/{totalPieces}";

        if (lastCount >= 0 && count > lastCount)
        {
            if (feedbackTarget != null)
            {
                feedbackTarget.DOKill();
                feedbackTarget.localScale = Vector3.one;
                feedbackTarget.DOPunchScale(
                    Vector3.one * feedbackPunchScale,
                    feedbackDuration,
                    5,
                    0.35f
                );
            }

            if (audioSource != null && pieceAddedClip != null)
                audioSource.PlayOneShot(pieceAddedClip);
        }

        lastCount = count;
    }

    private bool IsPortalPiece(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return false;

        if (database != null)
        {
            var def = database.Get(itemId);
            if (def != null && def.category == ItemCategory.Portal)
                return true;
        }

        return itemId.StartsWith(portalPiecePrefix)
            || itemId.StartsWith(legacyPortalPiecePrefix);
    }
}
