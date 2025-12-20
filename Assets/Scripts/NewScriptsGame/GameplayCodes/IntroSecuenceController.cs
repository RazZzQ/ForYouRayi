using UnityEngine;

public class IntroSecuenceController : MonoBehaviour
{
    [Header("Refs")]
    public GameObject oldStructureRoot;
    public PortalDrop portalDropPrefab; // prefab que cae y suelta piezas
    public Transform portalSpawnFromSky; // empty arriba (y alto)
    public Transform portalImpactPoint;  // donde cae

    [Header("Quest / Keys")]
    public string questStartInteractKey = "intro_start"; // opcional si quieres

    [Header("Timing")]
    public float delayBeforeDrop = 0.5f;

    private bool started;

    public void StartIntroSequence()
    {
        if (started) return;
        started = true;

        if (oldStructureRoot != null)
            oldStructureRoot.SetActive(false); // “desaparece” (si quieres fancy, luego le metemos dissolve)

        Invoke(nameof(DoDrop), delayBeforeDrop);
    }

    private void DoDrop()
    {
        if (portalDropPrefab == null) return;

        var drop = Instantiate(portalDropPrefab, portalSpawnFromSky.position, Quaternion.identity);
        drop.BeginDrop(portalImpactPoint.position);
    }
}
