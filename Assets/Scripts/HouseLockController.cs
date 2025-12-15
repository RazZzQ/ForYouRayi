using UnityEngine;
using UnityEngine.Events;

public class HouseLockController : MonoBehaviour
{
    [Header("House State")]
    public bool isLocked = true;
    public bool isCompleted = false;

    [Header("Visuals")]
    public Renderer targetRenderer;
    public float dissolveSpeed = 1f;
    private Material mat;
    private float dissolveAmount = 0f;

    [Header("Events")]
    public UnityEvent onUnlocked; // Se dispara cuando se desbloquea la casa

    void Start()
    {
        if (targetRenderer != null)
        {
            mat = targetRenderer.material;
            mat.SetFloat("_DissolveAmount", 0f);
        }
    }

    public void Lock()
    {
        isLocked = true;
        dissolveAmount = 0f;
        if (mat != null)
            mat.SetFloat("_DissolveAmount", 0f);
    }

    public void UnlockInstant()
    {
        isLocked = false;
        dissolveAmount = 1f;
        if (mat != null)
            mat.SetFloat("_DissolveAmount", 1f);
    }

    public void UnlockWithEffect()
    {
        if (!isLocked) return;
        isLocked = false;
        StartCoroutine(DissolveEffect());
    }

    private System.Collections.IEnumerator DissolveEffect()
    {
        while (dissolveAmount < 1f)
        {
            dissolveAmount += Time.deltaTime * dissolveSpeed;
            if (mat != null)
                mat.SetFloat("_DissolveAmount", dissolveAmount);

            yield return null;
        }

        onUnlocked?.Invoke(); // Llamamos el UnityEvent cuando termina
    }

    public void MarkCompleted()
    {
        isCompleted = true;
    }
}
