using UnityEngine;

public class SpiritInteract : MonoBehaviour
{
    public SpiritGate gate;

    public void Interact()
    {
        gate.Talk();
    }
}
