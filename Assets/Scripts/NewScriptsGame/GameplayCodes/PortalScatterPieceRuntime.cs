using UnityEngine;

public class PortalScatterPieceRuntime : MonoBehaviour
{
    [Header("Lock Shader Child")]
    public string lockChildName = "BloqAndUnbloqCubeShader";
    public string dissolveProperty = "_DissolveAmount";

    private Renderer[] lockRenderers;
    private MaterialPropertyBlock mpb;
    private int propId;

    private void Awake()
    {
        mpb = new MaterialPropertyBlock();
        propId = Shader.PropertyToID(dissolveProperty);
        CacheLockRenderers();
    }

    private void CacheLockRenderers()
    {
        var lockChild = FindChildRecursive(transform, lockChildName);
        if (lockChild != null)
        {
            lockRenderers = lockChild.GetComponentsInChildren<Renderer>(true);
            return;
        }

        lockRenderers = GetComponentsInChildren<Renderer>(true);
    }

    public void SetLocked(float dissolveValue01)
    {
        if (lockRenderers == null || lockRenderers.Length == 0)
            CacheLockRenderers();

        var lockChild = FindChildRecursive(transform, lockChildName);
        if (lockChild != null)
            lockChild.gameObject.SetActive(true);

        foreach (var r in lockRenderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetFloat(propId, Mathf.Clamp01(dissolveValue01));
            r.SetPropertyBlock(mpb);
        }
    }
    public void EnsureLockCubeCollider()
    {
        var lockChild = FindChildRecursive(transform, lockChildName);
        if (lockChild == null) return;

        var col = lockChild.GetComponent<BoxCollider>();
        if (col == null) col = lockChild.gameObject.AddComponent<BoxCollider>();

        col.isTrigger = false;
    }
    public void HideLockCompletely()
    {
        var lockChild = FindChildRecursive(transform, lockChildName);
        if (lockChild == null) return;

        // Apaga collider del bloqueo
        var bc = lockChild.GetComponent<BoxCollider>();
        if (bc != null) bc.enabled = false;

        // Apaga renderers del bloqueo
        foreach (var r in lockChild.GetComponentsInChildren<Renderer>(true))
            r.enabled = false;

        // Opcional: apagar objeto completo
        lockChild.gameObject.SetActive(false);
    }
    public void PrepareRuntimePiece(GameObject clone, string itemId, ItemDatabase itemDatabase = null)
    {
        var meshCollider = clone.GetComponent<MeshCollider>();
        if (meshCollider != null)
            meshCollider.convex = true;

        // ---------- Collider ----------
        if (clone.GetComponent<Collider>() == null)
        {
            var col = clone.AddComponent<BoxCollider>();
            col.isTrigger = false;
        }

        // ---------- PortalScatterPieceRuntime ----------
        var scatter = clone.GetComponent<PortalScatterPieceRuntime>();
        if (scatter == null)
            scatter = clone.AddComponent<PortalScatterPieceRuntime>();

        scatter.lockChildName = lockChildName;
        scatter.dissolveProperty = dissolveProperty;
        scatter.SetLocked(1f); // completamente bloqueado

        // ---------- PortalPieceRuntime ----------
        var pieceRuntime = clone.GetComponent<PortalPieceRuntime>();
        if (pieceRuntime == null)
            pieceRuntime = clone.AddComponent<PortalPieceRuntime>();

        pieceRuntime.itemId = itemId;
        pieceRuntime.scatter = scatter;

        if (itemDatabase != null)
            pieceRuntime.database = itemDatabase;
        else if (GameDatabaseProvider.I != null)
            pieceRuntime.database = GameDatabaseProvider.I.itemDatabase;
        else
            Debug.LogWarning("PortalScatterPieceRuntime: no hay ItemDatabase disponible.");

        // ---------- PieceLocator ----------
        var locator = clone.GetComponent<PieceLocator>();
        if (locator == null)
            locator = clone.AddComponent<PieceLocator>();

        pieceRuntime.locator = locator;

        // Activa ayuda visual cuando ya está en el suelo (bloqueada)
        var def = pieceRuntime.database?.Get(itemId);
        if (def != null)
            locator.Activate(def.auraColor);
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent == null || string.IsNullOrEmpty(childName)) return null;

        foreach (Transform child in parent)
        {
            if (child.name == childName)
                return child;

            var nested = FindChildRecursive(child, childName);
            if (nested != null)
                return nested;
        }

        return null;
    }
}
