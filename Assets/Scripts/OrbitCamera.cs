using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class OrbitCamera : MonoBehaviour
{
    public Transform target;
    [Header("Distance Settings")]
    public float minDistance;
    public float maxDistance;
    public float smooth;

    private CinemachineOrbitalFollow orbitalFollow;
    private float currentRadius;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        orbitalFollow = GetComponent<CinemachineOrbitalFollow>();
        currentRadius = orbitalFollow.Radius;
    }

    void LateUpdate()
    {
        if (target == null) return;

        float distance = Vector3.Distance(transform.position, target.position);

        // Si está muy cerca, alejamos un poco
        if (distance < minDistance)
        {
            currentRadius = Mathf.Lerp(currentRadius, maxDistance, Time.deltaTime * smooth);
        }
        else
        {
            // Si está a buena distancia, restauramos el radio normal
            currentRadius = Mathf.Lerp(currentRadius, orbitalFollow.Radius, Time.deltaTime * smooth);
        }

        // Actualiza el radio del Orbital Follow
        orbitalFollow.Radius = currentRadius;
    }
}
