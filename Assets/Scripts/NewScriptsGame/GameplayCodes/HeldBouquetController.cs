using UnityEngine;
using DG.Tweening;
using System;

public class HeldBouquetController : MonoBehaviour
{
    [Header("Inventory")]
    [SerializeField] private string bouquetItemId = "bouquet";
    [SerializeField] private bool addToInventoryOnPickup = true;

    [Header("Hand Visual")]
    [SerializeField] private Transform handAnchor;
    [SerializeField] private GameObject bouquetPrefab;
    [SerializeField] private bool forceRenderersEnabled = true;
    [SerializeField] private Vector3 heldLocalPosition = new(0.16f, -0.18f, 0.34f);
    [SerializeField] private Vector3 heldLocalEuler = new(8f, 165f, -12f);
    [SerializeField] private Vector3 heldLocalScale = Vector3.one;
    [SerializeField] private bool equipOnPickup = true;

    [Header("Equip Feel")]
    [SerializeField] private float equipDuration = 0.28f;
    [SerializeField] private float unequipDuration = 0.2f;
    [SerializeField] private float equipSettleDuration = 0.12f;
    [SerializeField] private Vector3 hiddenLocalOffset = new(0f, -0.25f, -0.15f);
    [SerializeField] private AudioSource equipAudioSource;
    [SerializeField] private AudioClip equipAudioClip;
    [SerializeField] private AudioClip unequipAudioClip;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private GameObject heldInstance;
    private bool isEquipped;
    private Tween equipTween;

    public event Action<bool> OnEquipmentChanged;
    public string ItemId => bouquetItemId;
    public bool HasBouquet => InventorySystem.I != null && InventorySystem.I.HasItem(bouquetItemId);
    public bool IsEquipped => isEquipped;

    private void OnEnable()
    {
        Log(
            $"Activo. itemId={bouquetItemId}, handAnchor={(handAnchor ? handAnchor.name : "NULL")}, " +
            $"prefab={(bouquetPrefab ? bouquetPrefab.name : "NULL")}."
        );
    }

    public void ToggleBouquet()
    {
        int amount = InventorySystem.I != null ? InventorySystem.I.GetAmount(bouquetItemId) : 0;
        Log($"ToggleBouquet. amount={amount}, has={HasBouquet}, equipped={isEquipped}, heldInstance={(heldInstance ? heldInstance.name : "NULL")}.");

        if (!HasBouquet)
        {
            Log("Todavia no tienes el ramo en el inventario.");
            return;
        }

        if (isEquipped)
            StoreBouquet();
        else
            EquipBouquet();
    }

    public void PickUpWorldBouquet(GameObject worldBouquet)
    {
        Log(
            $"PickUpWorldBouquet. worldBouquet={(worldBouquet ? worldBouquet.name : "NULL")}, " +
            $"inventory={(InventorySystem.I ? "OK" : "NULL")}, itemId={bouquetItemId}."
        );

        if (addToInventoryOnPickup && InventorySystem.I != null && !InventorySystem.I.HasItem(bouquetItemId))
        {
            InventorySystem.I.AddItem(bouquetItemId, 1);
            Log($"Agregado al inventario: {bouquetItemId}. amount={InventorySystem.I.GetAmount(bouquetItemId)}.");
        }

        if (worldBouquet != null)
            worldBouquet.SetActive(false);

        if (equipOnPickup && GetComponentInParent<HotbarController>() == null)
            EquipBouquet();
    }

    public void EquipBouquet()
    {
        Log("EquipBouquet solicitado.");

        if (handAnchor == null)
        {
            Debug.LogWarning("[HeldBouquetController] Hand Anchor no esta asignado; no se puede equipar el ramo.", this);
            return;
        }

        if (bouquetPrefab == null)
        {
            Debug.LogWarning("[HeldBouquetController] Bouquet Prefab no esta asignado; no se puede equipar el ramo.", this);
            return;
        }

        if (heldInstance == null)
        {
            heldInstance = Instantiate(bouquetPrefab, handAnchor);
            heldInstance.name = bouquetPrefab.name + "_Held";
            StripRuntimeComponents(heldInstance);
            Log($"Instanciado heldInstance={heldInstance.name}.");
        }

        equipTween?.Kill();
        heldInstance.transform.DOKill();
        heldInstance.transform.SetParent(handAnchor, false);
        heldInstance.transform.localPosition = heldLocalPosition + hiddenLocalOffset;
        heldInstance.transform.localRotation = Quaternion.Euler(heldLocalEuler);
        heldInstance.transform.localScale = heldLocalScale * 0.86f;
        heldInstance.SetActive(true);
        EnableVisuals(heldInstance);
        isEquipped = true;
        PlayEquipClip(equipAudioClip);

        equipTween = DOTween.Sequence()
            .Join(heldInstance.transform.DOLocalMove(heldLocalPosition, equipDuration).SetEase(Ease.OutCubic))
            .Join(heldInstance.transform.DOScale(heldLocalScale, equipDuration).SetEase(Ease.OutBack))
            .Append(heldInstance.transform.DOPunchPosition(Vector3.up * 0.015f, equipSettleDuration, 3, 0.25f));

        OnEquipmentChanged?.Invoke(true);
        Log($"Ramo equipado. activeSelf={heldInstance.activeSelf}, activeInHierarchy={heldInstance.activeInHierarchy}.");
    }

    public void StoreBouquet()
    {
        Log("StoreBouquet solicitado.");

        isEquipped = false;
        OnEquipmentChanged?.Invoke(false);

        if (heldInstance == null)
        {
            return;
        }

        equipTween?.Kill();
        heldInstance.transform.DOKill();
        PlayEquipClip(unequipAudioClip);
        equipTween = DOTween.Sequence()
            .Join(heldInstance.transform.DOLocalMove(heldLocalPosition + hiddenLocalOffset, unequipDuration).SetEase(Ease.InCubic))
            .Join(heldInstance.transform.DOScale(heldLocalScale * 0.8f, unequipDuration).SetEase(Ease.InCubic))
            .OnComplete(() =>
            {
                if (heldInstance != null)
                    heldInstance.SetActive(false);
            });

        Log("Ramo guardado.");
    }

    private void OnDisable()
    {
        equipTween?.Kill();
    }

    private void PlayEquipClip(AudioClip clip)
    {
        if (equipAudioSource != null && clip != null)
            equipAudioSource.PlayOneShot(clip);
    }

    private void StripRuntimeComponents(GameObject root)
    {
        foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;

        foreach (var rb in root.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
    }

    private void EnableVisuals(GameObject root)
    {
        if (root == null) return;

        int rendererCount = 0;
        int meshFilterCount = 0;
        int skinnedCount = 0;

        foreach (var meshFilter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            meshFilter.gameObject.SetActive(true);
            meshFilterCount++;
        }

        foreach (var skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            skinned.gameObject.SetActive(true);
            skinned.enabled = true;
            skinnedCount++;
        }

        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            renderer.gameObject.SetActive(true);
            if (forceRenderersEnabled)
                renderer.enabled = true;

            rendererCount++;
        }

        Log($"Visuales del ramo revisados. renderers={rendererCount}, meshFilters={meshFilterCount}, skinned={skinnedCount}, scale={root.transform.lossyScale}.");
    }

    private void Log(string message)
    {
        if (!debugLogs) return;
        Debug.Log($"[HeldBouquetController] {message}", this);
    }
}
