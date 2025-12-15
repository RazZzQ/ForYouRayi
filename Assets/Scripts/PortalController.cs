using DG.Tweening;
using UnityEngine;

public class PortalController : MonoBehaviour
{
    [Header("Referencias")]
    public ParticleSystem portalParticles;
    public Transform portalVisual; // El objeto visual del portal (mesh o sprite)

    [Header("Escala")]
    [SerializeField] private float finalScaleY; // Escala final en Y
    [SerializeField] private float scaleDuration; // Duración de la animación de escala
    [SerializeField] private float delayBetween; // Tiempo de espera entre partículas y escala

    void Start()
    {
        // Al inicio el portal está invisible en Y
        Vector3 startScale = portalVisual.localScale;
        startScale.y = 0f;
        portalVisual.localScale = startScale;

        // Creamos la secuencia de animación
        Sequence portalSequence = DOTween.Sequence();

        portalSequence.AppendInterval(4f);

        // 1. Encienden las partículas
        portalSequence.AppendCallback(() =>
        {
            portalParticles.Play();
        });

        // 2. Espera un poco antes de mostrar el portal
        portalSequence.AppendInterval(delayBetween);

        // 3. Escala el portal de Y = 0 hasta Y = finalScaleY
        portalSequence.Append(
            portalVisual.DOScaleY(finalScaleY, scaleDuration).SetEase(Ease.OutBack)
        );

        // (Opcional) 4. Después puedes seguir encadenando más efectos
        // portalSequence.Append(...);
    }
}
