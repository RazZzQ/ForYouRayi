using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PrefabSpawner : MonoBehaviour
{
    // Prefab a instanciar
    public GameObject prefab;

    // Limites en los ejes X, Y y Z
    public float minX = -10f;
    public float maxX = 10f;
    public float minY = 0f;
    public float maxY = 5f;
    public float minZ = -10f;
    public float maxZ = 10f;

    // Cantidad de prefabs a instanciar
    public int prefabCount = 10;

    // Radio de comprobación para detectar colisiones
    public float checkRadius = 1f;

    // Layer del suelo
    public LayerMask groundLayer;

    void Start()
    {
        SpawnPrefabs();
    }

    void SpawnPrefabs()
    {
        for (int i = 0; i < prefabCount; i++)
        {
            // Genera una posición aleatoria dentro de los límites 3D
            float randomX = Random.Range(minX, maxX);
            float randomY = Random.Range(minY, maxY);
            float randomZ = Random.Range(minZ, maxZ);
            Vector3 spawnPosition = new Vector3(randomX, randomY, randomZ);

            // Definir la rotación con -90 grados en el eje X
            Quaternion spawnRotation = Quaternion.Euler(-90f, 0f, 0f);

            // Detectar todos los colliders en el radio de checkRadius
            Collider[] hitColliders = Physics.OverlapSphere(spawnPosition, checkRadius);

            bool shouldDestroy = false;

            foreach (Collider hitCollider in hitColliders)
            {
                // Si el objeto colisionado no está en el layer del suelo, marcamos para destruir
                if (hitCollider.gameObject.layer != LayerMask.NameToLayer("GroundLayer"))
                {
                    shouldDestroy = true;
                    break;
                }
            }

            // Si no hay colisión con objetos fuera del suelo, instanciamos el prefab
            GameObject spawnedPrefab = Instantiate(prefab, spawnPosition, spawnRotation);

            // Si se marcó para destruir, destruimos el prefab
            if (shouldDestroy)
            {
                Debug.Log("El prefab colisionó con algo que no es el suelo, destruyendo prefab.");
                Destroy(spawnedPrefab);
            }
        }
    }
}
