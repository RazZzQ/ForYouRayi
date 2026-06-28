using System;
using DG.Tweening;
using UnityEngine;

public class PlayerEquipmentController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private ItemDatabase database;
    [SerializeField] private Transform handAnchor;
    [SerializeField] private HeldBouquetController bouquetController;

    [Header("Equip Feel")]
    [SerializeField] private float equipDuration = 0.28f;
    [SerializeField] private float unequipDuration = 0.2f;
    [SerializeField] private Vector3 hiddenLocalOffset = new(0f, -0.25f, -0.15f);
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip equipAudioClip;
    [SerializeField] private AudioClip unequipAudioClip;

    public event Action<string> OnEquippedItemChanged;
    public string EquippedItemId { get; private set; }
    public bool IsTransitioning { get; private set; }

    private GameObject heldInstance;
    private Tween transitionTween;

    private void Awake()
    {
        if (bouquetController == null)
            bouquetController = GetComponentInChildren<HeldBouquetController>(true);
        if (database == null && GameDatabaseProvider.I != null)
            database = GameDatabaseProvider.I.itemDatabase;
    }

    private void OnDisable()
    {
        transitionTween?.Kill();
        SetTransitioning(false);
    }

    public bool Equip(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
        {
            Unequip();
            return true;
        }

        if (InventorySystem.I == null || !InventorySystem.I.HasItem(itemId))
        {
            Debug.LogWarning($"[PlayerEquipmentController] El item '{itemId}' ya no existe en inventario.", this);
            Unequip();
            return false;
        }

        if (database == null && GameDatabaseProvider.I != null)
            database = GameDatabaseProvider.I.itemDatabase;

        ItemDefinition definition = database != null ? database.Get(itemId) : null;
        if (definition == null || !definition.canEquip)
            return false;

        if (EquippedItemId == itemId && !IsTransitioning)
            return true;

        UnequipImmediate();
        EquippedItemId = itemId;

        if (bouquetController != null && bouquetController.ItemId == itemId)
        {
            bouquetController.EquipBouquet();
            OnEquippedItemChanged?.Invoke(EquippedItemId);
            return true;
        }

        if (definition.prefabInHand == null || handAnchor == null)
        {
            Debug.LogWarning($"[PlayerEquipmentController] '{itemId}' no tiene Prefab In Hand o Hand Anchor.", this);
            EquippedItemId = null;
            OnEquippedItemChanged?.Invoke(null);
            return false;
        }

        heldInstance = Instantiate(definition.prefabInHand, handAnchor);
        heldInstance.name = definition.prefabInHand.name + "_Held";
        StripPhysics(heldInstance);

        Transform held = heldInstance.transform;
        held.localRotation = Quaternion.Euler(definition.heldLocalEuler);
        held.localPosition = definition.heldLocalPosition + hiddenLocalOffset;
        held.localScale = definition.heldLocalScale * 0.86f;

        SetTransitioning(true);
        PlayClip(equipAudioClip);
        transitionTween = DOTween.Sequence()
            .Join(held.DOLocalMove(definition.heldLocalPosition, equipDuration).SetEase(Ease.OutCubic))
            .Join(held.DOScale(definition.heldLocalScale, equipDuration).SetEase(Ease.OutBack))
            .OnComplete(() => SetTransitioning(false));

        OnEquippedItemChanged?.Invoke(EquippedItemId);
        return true;
    }

    public void Unequip()
    {
        if (bouquetController != null && bouquetController.IsEquipped)
            bouquetController.StoreBouquet();

        EquippedItemId = null;
        OnEquippedItemChanged?.Invoke(null);

        if (heldInstance == null)
            return;

        transitionTween?.Kill();
        SetTransitioning(true);
        PlayClip(unequipAudioClip);
        GameObject instanceToDestroy = heldInstance;
        heldInstance = null;

        transitionTween = instanceToDestroy.transform
            .DOLocalMove(instanceToDestroy.transform.localPosition + hiddenLocalOffset, unequipDuration)
            .SetEase(Ease.InCubic)
            .OnComplete(() =>
            {
                if (instanceToDestroy != null)
                    Destroy(instanceToDestroy);
                SetTransitioning(false);
            });
    }

    private void UnequipImmediate()
    {
        transitionTween?.Kill();
        if (heldInstance != null)
            Destroy(heldInstance);
        heldInstance = null;

        if (bouquetController != null && bouquetController.IsEquipped)
            bouquetController.StoreBouquet();
    }

    private void SetTransitioning(bool value)
    {
        IsTransitioning = value;
    }

    private void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    private static void StripPhysics(GameObject root)
    {
        foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;

        foreach (var rigidbody in root.GetComponentsInChildren<Rigidbody>(true))
        {
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;
            rigidbody.detectCollisions = false;
        }
    }
}
