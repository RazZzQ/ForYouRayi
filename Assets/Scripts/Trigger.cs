using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Trigger : MonoBehaviour
{
    public CommentManager commentManager;  // Referencia al CommentManager para activarlo

    // Detecta si el jugador entra en el trigger
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Trigger"))
        {
            // Llamar al método que inicia la presentación de textos
            commentManager.StartDialogue();  // Inicia el diálogo
        }
    }
}
