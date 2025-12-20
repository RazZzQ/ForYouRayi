using UnityEngine;

public class PortalPiece : MonoBehaviour
{
    [Header("IDs")]
    public string pieceId = "piece_01";

    [Header("Lock Shader")]
    public Renderer lockRenderer;               // el renderer del cubo con tu shader
    public string dissolveProperty = "_DissolveAmount";
    [Range(0f, 1f)] public float dissolve = 1f; // 1 = bloqueado, 0 = liberado

    [Header("State")]
    public bool isUnlocked;
    public bool isCollected;

    [Header("Scatter Physics")]
    public Rigidbody rb;
    public float destroyRbAfter = 2.0f;

    private MaterialPropertyBlock mpb;
    private int propId;

    private void Awake()
    {
        propId = Shader.PropertyToID(dissolveProperty);
        mpb = new MaterialPropertyBlock();
        ApplyDissolve();
        SetLockedVisualActive(true);
    }

    public void ScatterFrom(Vector3 origin, float force, float radius, float upModifier)
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();

        rb.mass = 1f;
        rb.AddExplosionForce(force, origin, radius, force * upModifier, ForceMode.Impulse);
        rb.AddTorque(Random.insideUnitSphere * (force * 0.8f), ForceMode.Impulse);

        if (destroyRbAfter > 0f)
            Destroy(rb, destroyRbAfter);
    }

    public void SetDissolve(float value01)
    {
        dissolve = Mathf.Clamp01(value01);
        ApplyDissolve();

        if (dissolve <= 0f && !isUnlocked)
            Unlock();
    }

    private void ApplyDissolve()
    {
        if (lockRenderer == null) return;
        lockRenderer.GetPropertyBlock(mpb);
        mpb.SetFloat(propId, dissolve);
        lockRenderer.SetPropertyBlock(mpb);
    }

    private void Unlock()
    {
        isUnlocked = true;
        SetLockedVisualActive(false);
        // aquí puedes jugar SFX/VFX de liberación
    }

    private void SetLockedVisualActive(bool active)
    {
        if (lockRenderer != null)
            lockRenderer.gameObject.SetActive(active);
    }
}
