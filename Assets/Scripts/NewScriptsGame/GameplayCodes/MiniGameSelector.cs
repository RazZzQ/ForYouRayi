using UnityEngine;

public class MiniGameSelector : MonoBehaviour
{
    public MonoBehaviour[] miniGameBehaviours; // deben implementar IMiniGame

    public IMiniGame GetRandom()
    {
        if (miniGameBehaviours == null || miniGameBehaviours.Length == 0) return null;
        var mb = miniGameBehaviours[Random.Range(0, miniGameBehaviours.Length)];
        return mb as IMiniGame;
    }
}
