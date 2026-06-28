using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

public class PortalRebuildSequence : MonoBehaviour
{
    [Header("Portal")]
    [SerializeField] private GameObject portalRoot;
    [SerializeField] private PortalCrash portalCrash;
    [SerializeField] private Transform portalVisualRoot;
    [SerializeField] private bool activatePortalRoot = true;
    [SerializeField] private bool restoreCrashPortalCollision = true;

    [Header("Placement")]
    [SerializeField] private bool forceRebuiltY = true;
    [SerializeField] private float rebuiltY = 0f;

    [Header("Assembly Pieces")]
    [SerializeField] private Transform[] assemblyPieces;
    [SerializeField] private bool collectDirectChildrenWhenEmpty;
    [SerializeField] private Vector3 pieceStartOffset = new Vector3(0f, 3f, 0f);
    [SerializeField] private float pieceDelay = 0.12f;
    [SerializeField] private float pieceMoveDuration = 0.55f;
    [SerializeField] private Ease pieceMoveEase = Ease.OutCubic;

    [Header("Activation")]
    [SerializeField] private Collider travelTrigger;
    [SerializeField] private Collider[] solidColliders;
    [SerializeField] private ParticleSystem[] rebuildVfx;
    [SerializeField] private ParticleSystem[] activeVfx;
    [SerializeField] private Light portalLight;
    [SerializeField] private float activeLightIntensity = 4f;
    [SerializeField] private float lightFadeDuration = 0.45f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip rebuildClip;
    [SerializeField] private AudioClip activeClip;

    [Header("Events")]
    public UnityEvent onRebuildStarted;
    public UnityEvent onPortalActivated;

    private Coroutine routine;

    public bool IsRunning => routine != null;
    public bool IsActive { get; private set; }

    public void Play(GameObject runtimePortalRoot = null)
    {
        if (routine != null)
            StopCoroutine(routine);

        routine = StartCoroutine(Run(runtimePortalRoot));
    }

    public void PrepareForExternalAssembly(GameObject runtimePortalRoot = null)
    {
        IsActive = false;
        ConfigureRuntimePortal(runtimePortalRoot);
        SetSolidColliders(true);
        SetTravelTrigger(false);
    }

    public void ActivateAfterExternalAssembly(GameObject runtimePortalRoot = null)
    {
        ConfigureRuntimePortal(runtimePortalRoot);

        PlayOneShot(activeClip);
        PlayParticles(activeVfx);
        FadeLightOn();
        SetTravelTrigger(true);

        IsActive = true;
        onPortalActivated?.Invoke();
    }

    private IEnumerator Run(GameObject runtimePortalRoot)
    {
        IsActive = false;

        ConfigureRuntimePortal(runtimePortalRoot);

        SetSolidColliders(true);
        SetTravelTrigger(false);

        onRebuildStarted?.Invoke();
        PlayOneShot(rebuildClip);
        PlayParticles(rebuildVfx);

        var pieces = ResolvePieces();
        if (pieces.Count > 0)
        {
            yield return AnimatePieces(pieces);
        }
        else if (portalRoot != null)
        {
            portalRoot.transform.DOKill();
            yield return portalRoot.transform
                .DOPunchScale(Vector3.one * 0.08f, 0.45f, 8, 0.7f)
                .WaitForCompletion();
        }

        ActivateAfterExternalAssembly();
        routine = null;
    }

    private void ConfigureRuntimePortal(GameObject runtimePortalRoot)
    {
        if (runtimePortalRoot != null)
            portalRoot = runtimePortalRoot;

        if (portalRoot == null)
            portalRoot = gameObject;

        if (portalCrash == null && portalRoot != null)
            portalCrash = portalRoot.GetComponent<PortalCrash>();

        if (activatePortalRoot && portalRoot != null)
            portalRoot.SetActive(true);

        ApplyRebuiltPlacement();

        if (restoreCrashPortalCollision && portalCrash != null)
            portalCrash.PrepareForRebuiltPortal();
    }

    private List<Transform> ResolvePieces()
    {
        var result = new List<Transform>();

        if (assemblyPieces != null)
        {
            foreach (var piece in assemblyPieces)
            {
                if (piece != null && !result.Contains(piece))
                    result.Add(piece);
            }
        }

        if (result.Count == 0 && collectDirectChildrenWhenEmpty && portalVisualRoot != null)
        {
            foreach (Transform child in portalVisualRoot)
                result.Add(child);
        }

        return result;
    }

    private void ApplyRebuiltPlacement()
    {
        if (!forceRebuiltY || portalRoot == null) return;

        Vector3 p = portalRoot.transform.position;
        portalRoot.transform.position = new Vector3(p.x, rebuiltY, p.z);
    }

    private IEnumerator AnimatePieces(List<Transform> pieces)
    {
        var sequence = DOTween.Sequence();

        for (int i = 0; i < pieces.Count; i++)
        {
            var piece = pieces[i];
            Vector3 finalLocalPosition = piece.localPosition;
            Quaternion finalLocalRotation = piece.localRotation;
            Vector3 finalLocalScale = piece.localScale;

            piece.gameObject.SetActive(true);
            piece.localPosition = finalLocalPosition + pieceStartOffset;
            piece.localRotation = finalLocalRotation * Quaternion.Euler(0f, 80f, 0f);
            piece.localScale = Vector3.zero;
            piece.DOKill();

            float at = i * pieceDelay;
            sequence.Insert(at, piece.DOLocalMove(finalLocalPosition, pieceMoveDuration).SetEase(pieceMoveEase));
            sequence.Insert(at, piece.DOLocalRotate(finalLocalRotation.eulerAngles, pieceMoveDuration).SetEase(pieceMoveEase));
            sequence.Insert(at, piece.DOScale(finalLocalScale, pieceMoveDuration).SetEase(Ease.OutBack));
        }

        yield return sequence.WaitForCompletion();
    }

    private void SetTravelTrigger(bool enabled)
    {
        if (travelTrigger == null) return;

        travelTrigger.enabled = enabled;
        travelTrigger.isTrigger = true;
    }

    private void SetSolidColliders(bool enabled)
    {
        if (solidColliders == null) return;

        foreach (var col in solidColliders)
        {
            if (col == null) continue;
            col.enabled = enabled;
            col.isTrigger = false;
        }
    }

    private void PlayParticles(ParticleSystem[] systems)
    {
        if (systems == null) return;

        foreach (var ps in systems)
        {
            if (ps != null)
                ps.Play();
        }
    }

    private void PlayOneShot(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    private void FadeLightOn()
    {
        if (portalLight == null) return;

        portalLight.enabled = true;
        portalLight.intensity = 0f;
        StartCoroutine(FadeLightIntensity(portalLight, activeLightIntensity, lightFadeDuration));
    }

    private IEnumerator FadeLightIntensity(Light targetLight, float targetIntensity, float duration)
    {
        float start = targetLight.intensity;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration));
            targetLight.intensity = Mathf.Lerp(start, targetIntensity, t);
            yield return null;
        }

        targetLight.intensity = targetIntensity;
    }
}
