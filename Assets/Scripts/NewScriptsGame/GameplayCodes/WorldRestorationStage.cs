using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class WorldRestorationStage : MonoBehaviour
{
    [Header("Activation")]
    [SerializeField, Range(1, 6)] private int requiredPieceCount = 1;
    [SerializeField] private bool activateWhenPortalReady;
    [SerializeField] private GameObject visualRoot;

    [Header("Reveal")]
    [SerializeField] private List<GameObject> revealInOrder = new();
    [SerializeField, Min(0f)] private float revealStagger = 0.08f;
    [SerializeField] private ParticleSystem stageParticles;
    [SerializeField] private AudioSource stageAudio;

    [Header("Events")]
    [SerializeField] private UnityEvent onActivated;

    public int RequiredPieceCount => requiredPieceCount;
    public bool ActivateWhenPortalReady => activateWhenPortalReady;
    public bool IsActivated { get; private set; }

    public void Configure(int pieceCount, bool portalReadyStage, GameObject newVisualRoot = null)
    {
        requiredPieceCount = Mathf.Clamp(pieceCount, 1, 6);
        activateWhenPortalReady = portalReadyStage;
        if (newVisualRoot != null)
            visualRoot = newVisualRoot;
    }

    public void PrepareHidden()
    {
        IsActivated = false;

        GameObject root = visualRoot != null ? visualRoot : gameObject;
        if (root != gameObject)
            root.SetActive(false);

        for (int i = 0; i < revealInOrder.Count; i++)
            if (revealInOrder[i] != null)
                revealInOrder[i].SetActive(false);

        if (stageParticles != null)
            stageParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public IEnumerator Reveal()
    {
        if (IsActivated)
            yield break;

        IsActivated = true;
        GameObject root = visualRoot != null ? visualRoot : gameObject;
        root.SetActive(true);

        for (int i = 0; i < revealInOrder.Count; i++)
        {
            GameObject revealObject = revealInOrder[i];
            if (revealObject == null)
                continue;

            revealObject.SetActive(true);
            if (revealStagger > 0f)
                yield return new WaitForSeconds(revealStagger);
        }

        if (stageParticles != null)
            stageParticles.Play(true);
        if (stageAudio != null)
            stageAudio.Play();

        onActivated?.Invoke();
    }
}
