using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class PortalAbsorptionSequence : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Transform portalCenter;
    [SerializeField] private NewPlayerController playerController;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private CanvasGroup fadeCanvas;

    [Header("Motion")]
    [SerializeField] private float pullDuration = 1.35f;
    [SerializeField] private float liftHeight = 1.2f;
    [SerializeField] private float shrinkScale = 0.25f;
    [SerializeField] private Ease pullEase = Ease.InOutCubic;

    [Header("VFX")]
    [SerializeField] private ParticleSystem[] absorptionVfx;
    [SerializeField] private Light portalLight;
    [SerializeField] private float lightPulseIntensity = 7f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip absorptionClip;

    [Header("Scene")]
    [SerializeField] private bool loadSceneOnComplete;
    [SerializeField] private string sceneToLoad;
    [SerializeField] private float fadeDuration = 0.45f;
    [SerializeField] private bool restorePlayerWhenNoSceneLoad = true;

    [Header("Events")]
    public UnityEvent onAbsorptionStarted;
    public UnityEvent onAbsorptionCompleted;

    private bool running;

    public void Begin(Transform player)
    {
        if (running || player == null) return;
        StartCoroutine(Run(player));
    }

    private IEnumerator Run(Transform player)
    {
        running = true;

        if (playerController == null)
            playerController = player.GetComponent<NewPlayerController>();

        if (characterController == null)
            characterController = player.GetComponent<CharacterController>();

        if (portalCenter == null)
            portalCenter = transform;

        onAbsorptionStarted?.Invoke();
        PlayParticles();

        if (audioSource != null && absorptionClip != null)
            audioSource.PlayOneShot(absorptionClip);

        if (playerController != null)
            playerController.SetControlLocked(PlayerControlLockReason.Transition, true);

        if (characterController != null)
            characterController.enabled = false;

        Vector3 originalScale = player.localScale;
        Vector3 targetPosition = portalCenter.position + Vector3.up * liftHeight;

        var sequence = DOTween.Sequence();
        sequence.Join(player.DOMove(targetPosition, pullDuration).SetEase(pullEase));
        sequence.Join(player.DOScale(originalScale * shrinkScale, pullDuration).SetEase(Ease.InCubic));

        if (portalLight != null)
            StartCoroutine(PulseLight(portalLight, lightPulseIntensity, pullDuration));

        yield return sequence.WaitForCompletion();

        if (fadeCanvas != null)
        {
            fadeCanvas.gameObject.SetActive(true);
            fadeCanvas.alpha = 0f;
            fadeCanvas.blocksRaycasts = true;
            yield return fadeCanvas.DOFade(1f, fadeDuration).WaitForCompletion();
        }

        onAbsorptionCompleted?.Invoke();

        if (loadSceneOnComplete && !string.IsNullOrWhiteSpace(sceneToLoad))
        {
            SceneManager.LoadScene(sceneToLoad);
        }
        else if (restorePlayerWhenNoSceneLoad)
        {
            player.localScale = originalScale;

            if (characterController != null)
                characterController.enabled = true;

            if (playerController != null)
                playerController.SetControlLocked(PlayerControlLockReason.Transition, false);

            if (fadeCanvas != null)
            {
                fadeCanvas.blocksRaycasts = false;
                fadeCanvas.DOFade(0f, fadeDuration);
            }

            running = false;
        }
    }

    private void PlayParticles()
    {
        if (absorptionVfx == null) return;

        foreach (var ps in absorptionVfx)
        {
            if (ps != null)
                ps.Play();
        }
    }

    private IEnumerator PulseLight(Light targetLight, float targetIntensity, float duration)
    {
        float start = targetLight.intensity;
        float halfDuration = Mathf.Max(0.001f, duration * 0.5f);

        for (int phase = 0; phase < 2; phase++)
        {
            float from = phase == 0 ? start : targetIntensity;
            float to = phase == 0 ? targetIntensity : start;
            float elapsed = 0f;

            while (elapsed < halfDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / halfDuration);
                targetLight.intensity = Mathf.Lerp(from, to, t);
                yield return null;
            }
        }

        targetLight.intensity = start;
    }
}
