using System.Collections.Generic;
using UnityEngine;

public class SpawnInsideCube : MonoBehaviour
{
    [Header("Prefab a instanciar (debe tener BoxColliders)")]
    public GameObject prefab;

    [Header("Cantidad de objetos a instanciar")]
    public int amountToSpawn = 20;

    [Header("Número máximo de intentos por objeto")]
    public int maxAttemptsPerObject = 40;

    private Vector3 cubeSize;
    private List<Bounds> placedBounds = new List<Bounds>();

    void Start()
    {
        cubeSize = transform.localScale;
        SpawnObjects();
    }

    void SpawnObjects()
    {
        if (prefab == null)
        {
            Debug.LogWarning("No asignaste un prefab en " + gameObject.name);
            return;
        }

        // Analiza el tamaño real del prefab usando sus box colliders
        Bounds prefabBounds = CalculatePrefabBounds();

        for (int i = 0; i < amountToSpawn; i++)
        {
            bool placed = false;

            for (int attempt = 0; attempt < maxAttemptsPerObject; attempt++)
            {
                Vector3 pos = GenerateRandomPosInsideCube();
                Bounds newBounds = new Bounds(pos, prefabBounds.size);

                if (!IsOverlapping(newBounds))
                {
                    Instantiate(prefab, pos, Quaternion.identity);
                    placedBounds.Add(newBounds);
                    placed = true;
                    break;
                }
            }

            if (!placed)
            {
                Debug.LogWarning($"No se encontró espacio para el objeto #{i + 1}");
            }
        }
    }

    Bounds CalculatePrefabBounds()
    {
        BoxCollider[] colliders = prefab.GetComponentsInChildren<BoxCollider>();

        if (colliders.Length == 0)
        {
            Debug.LogError("El prefab NO tiene BoxColliders.");
            return new Bounds(Vector3.zero, Vector3.one);
        }

        // Inicializa bounds basado en el primero
        Bounds totalBounds = colliders[0].bounds;

        // Encapsula todos los colliders para obtener un bounding total
        foreach (var col in colliders)
            totalBounds.Encapsulate(col.bounds);

        return new Bounds(Vector3.zero, totalBounds.size);
    }

    bool IsOverlapping(Bounds newObj)
    {
        foreach (Bounds b in placedBounds)
        {
            if (b.Intersects(newObj))
                return true;
        }
        return false;
    }

    Vector3 GenerateRandomPosInsideCube()
    {
        float x = Random.Range(-cubeSize.x / 2f, cubeSize.x / 2f);
        float z = Random.Range(-cubeSize.z / 2f, cubeSize.z / 2f);

        return new Vector3(
            transform.position.x + x,
            0f,
            transform.position.z + z
        );
    }
}
