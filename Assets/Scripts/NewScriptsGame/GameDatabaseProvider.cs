using UnityEngine;

public class GameDatabaseProvider : MonoBehaviour
{
    public static GameDatabaseProvider I { get; private set; }

    [Header("Databases")]
    public ItemDatabase itemDatabase;
    public MiniGameDatabase miniGameDatabase;

    private void Awake()
    {
        if (I != null)
        {
            Destroy(gameObject);
            return;
        }

        I = this;
        DontDestroyOnLoad(gameObject);
    }
}
