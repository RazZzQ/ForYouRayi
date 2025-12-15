using UnityEngine;
using UnityEngine.Events;

public class GameProgressManager : MonoBehaviour
{
    public static GameProgressManager Instance;

    [Header("Houses in Order")]
    [SerializeField] private HouseLockController[] houses; // Asigna manualmente en el Inspector en orden

    [Header("Events")]
    public UnityEvent onAllHousesCompleted;

    private int currentHouseIndex = 0;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        // Bloquea todas menos la primera
        for (int i = 0; i < houses.Length; i++)
        {
            if (i == 0)
                houses[i].UnlockInstant(); // Primera casa disponible
            else
                houses[i].Lock();
        }
    }

    // Se llama cuando el jugador termina el minijuego de la casa actual
    public void CompleteCurrentHouse()
    {
        if (currentHouseIndex < houses.Length)
        {
            houses[currentHouseIndex].MarkCompleted();
            currentHouseIndex++;

            if (currentHouseIndex < houses.Length)
            {
                houses[currentHouseIndex].UnlockWithEffect();
            }
            else
            {
                Debug.Log("Todas las casas completadas.");
                onAllHousesCompleted?.Invoke();
            }
        }
    }
}
