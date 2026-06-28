using UnityEngine;

public class DontDestrolOnLoadSelf : MonoBehaviour
{
    [Tooltip("ID único para evitar duplicados (ej: HUD_Quest)")]
    public string uniqueId = "HUD_Quest";

    private void Awake()
    {
        // Si ya existe otro con el mismo uniqueId, destruye este.
        var all = FindObjectsByType<DontDestrolOnLoadSelf>(FindObjectsSortMode.None);
        foreach (var d in all)
        {
            if (d == this) continue;
            if (d.uniqueId == uniqueId)
            {
                Destroy(gameObject);
                return;
            }
        }

        DontDestroyOnLoad(transform.root.gameObject);
    }
}
