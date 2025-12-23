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

    [Header("Locator")]
    public Color locatorColor = Color.cyan;

    [Tooltip("Si quieres que el locator siga encendido cuando ya se desbloqueó (pero aún está en el suelo).")]
    public bool locatorWhenUnlocked = true;

    void Awake()
    {
        // Auto-busca en hijos si no está asignado
        if (!locator)
            locator = GetComponentInChildren<PieceLocator>(true);
    }

    void Start()
    {
        // Estado inicial: está suelto -> locator ON
        SetLocatorIdleState();
    }

    public string GetHoverName()
    {
        var def = database.Get(itemId);
        return def != null ? def.displayName : "Objeto";
    }

    public void Interact()
    {
        if (locator) locator.Deactivate();

        if (locked)
        {
            var ctx = BuildContextForPiece();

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
                    {
                        Unlock();
                        // Si se desbloqueó pero sigue suelto, decide si se enciende o no
                        SetLocatorIdleState();
                    }
                    else
                    {
                        // Falló/canceló: sigue suelto -> locator ON
                        SetLocatorIdleState();
                    }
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
        QuestManager.I.NotifyCollect("portal_piece", 1);
        Destroy(gameObject, 0.4f);
    }

    private void SetLocatorIdleState()
    {
        if (!locator) return;

        // "Suelto" -> ON
        // Si está desbloqueado y tú NO quieres locator, apágalo con el bool.
        if (!locked && !locatorWhenUnlocked)
        {
            locator.Deactivate();
            return;
        }

        locator.Activate(locatorColor);
    }

    private MiniGameContext BuildContextForPiece()
    {
        var def = database.Get(itemId);

        int importance = def != null ? def.importance : 1;

        // Elegir banda por probabilidad
        var band = DifficultySelector.PickBand(importance);
        int difficulty10 = DifficultySelector.PickDifficulty10(band);

        // Tag según importancia
        string tag = importance >= 4 ? "portal_key" : "portal_common";

        return new MiniGameContext
        {
            contextTag = tag,
            difficulty = difficulty10,
            player = null,
            targetId = itemId
        };
    }
}
