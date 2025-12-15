using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ObjectInteractableDialogue : MonoBehaviour
{
    public TextMeshProUGUI textDisplay;             // El TextMeshPro en el entorno 3D donde se mostrarán los textos
    public float typingSpeed = 0.05f;           // Velocidad a la que aparecen los caracteres
    public string[] sentences;                  // Lista de frases/textos que aparecerán
    public GameObject player;                   // Referencia al jugador
    private PlayerController playerMovement;    // Script de movimiento del jugador (desactivar)

    private bool isTyping = false;              // Si actualmente está escribiendo el texto
    private int index = 0;                      // Índice actual del texto

    private bool dialogueStarted = false;       // Controla si el diálogo ha comenzado

    void Start()
    {
        // Inicializar el TextMeshPro vacío
        textDisplay.text = "";

        // Obtener referencia al script de movimiento del jugador
        playerMovement = player.GetComponent<PlayerController>();
    }

    // Método que inicia el diálogo al recoger el objeto
    public void StartDialogue()
    {
        if (!dialogueStarted)
        {
            dialogueStarted = true;
            playerMovement.enabled = false;  // Desactivar movimiento del jugador, pero no la cámara
            ShowNextSentence();
        }
    }

    void Update()
    {
        if (dialogueStarted && Input.GetKeyDown(KeyCode.Space))
        {
            if (isTyping)
            {
                // Mostrar el texto completo instantáneamente si está escribiendo
                StopAllCoroutines();
                textDisplay.text = sentences[index];
                isTyping = false;
            }
            else
            {
                // Mostrar el siguiente texto
                ShowNextSentence();
            }
        }
    }

    // Mostrar la siguiente oración
    public void ShowNextSentence()
    {
        if (index < sentences.Length)
        {
            StartCoroutine(TypeSentence(sentences[index]));
            index++;
        }
        else
        {
            EndDialogue();  // Finalizar el diálogo cuando se acaban las oraciones
        }
    }

    // Corutina para escribir los caracteres del texto poco a poco
    IEnumerator TypeSentence(string sentence)
    {
        isTyping = true;
        textDisplay.text = "";  // Iniciar vacío

        foreach (char letter in sentence.ToCharArray())
        {
            textDisplay.text += letter;
            yield return new WaitForSeconds(typingSpeed);  // Controla la velocidad de escritura
        }

        isTyping = false;
    }

    // Finalizar el diálogo
    public void EndDialogue()
    {
        // Rehabilitar el movimiento del jugador
        playerMovement.enabled = true;

        // Borrar el texto del TextMeshPro
        textDisplay.text = "";

        // Marcar el diálogo como finalizado
        dialogueStarted = false;
    }
}
