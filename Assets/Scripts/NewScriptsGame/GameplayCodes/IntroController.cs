using UnityEngine;

public class IntroController : MonoBehaviour
{
    [Header("Scene Refs")]
    public GameObject oldStructureRoot;

    [Header("Portal Prefab")]
    public GameObject portalPrefab;      // prefab del portal (el mismo final)
    public Transform spawnFromSky;       // punto alto
    public float forwardPush = 0f;        // opcional
    public float downwardPush = 0f;       // opcional

    private GameObject spawnedPortal;

    public void StartIntro()
    {
        // Paso 1: desaparece estructura vieja
        if (oldStructureRoot != null)
            oldStructureRoot.SetActive(false);

        // Paso 2: spawnea portal en el cielo
        if (portalPrefab == null || spawnFromSky == null) return;

        spawnedPortal = Instantiate(
            portalPrefab,
            spawnFromSky.position,
            spawnFromSky.rotation
        );

        var rb = spawnedPortal.GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (forwardPush != 0f)
                rb.AddForce(spawnFromSky.forward * forwardPush, ForceMode.Impulse);

            if (downwardPush != 0f)
                rb.AddForce(Vector3.down * downwardPush, ForceMode.Impulse);
        }
    }
}
