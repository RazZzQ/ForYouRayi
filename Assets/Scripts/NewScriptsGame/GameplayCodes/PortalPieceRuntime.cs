using UnityEngine;
using DG.Tweening;
public class PortalPieceRuntime : MonoBehaviour, IInteractable, IHoverable
{
    public string itemId;
    public ItemDatabase database;
    public PortalScatterPieceRuntime scatter;
    public PieceLocator locator;

    public AudioSource audioSource;
    public AudioClip pickupSound;

    public bool locked = true;

    public string GetHoverName()
    {
        var def = database.Get(itemId);
        return def != null ? def.displayName : "Objeto";
    }

    public void Interact()
    {
        if (locked)
    {
        var ctx = new MiniGameContext
        {
            contextTag = "portal_piece",
            difficulty = 1,
            player = null,
            targetId = itemId
        };

        MiniGameManager.I.PlayRandom(
            ctx,
            progress01 =>
            {
                // baja dissolve con progress
                if (scatter != null)
                    scatter.SetLocked(1f - progress01);
            },
            result =>
            {
                if (result == MiniGameResult.Success)
                    Unlock();
            }
        );

        return;
    }

    Collect();
    }

    public void Unlock()
    {
        locked = false;
        scatter.HideLockCompletely();
        locator.Deactivate();
    }

    void Collect()
    {
        // ✨ animación mágica
        transform.DOScale(0f, 0.35f).SetEase(Ease.InBack);

        if (audioSource && pickupSound)
            audioSource.PlayOneShot(pickupSound);

        InventorySystem.I.AddItem(itemId, 1);

        Destroy(gameObject, 0.4f);
    }
}
