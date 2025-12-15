using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using System;
public class CommentManager : MonoBehaviour
{
    public TextMeshProUGUI textDisplay;   // El TextMeshPro donde se mostrarán los textos
    public float typingSpeed = 0.05f;     // Velocidad a la que aparecen los caracteres
    public string[] sentences;            // Lista de frases/textos que aparecerán
    public GameObject prefabToInstantiate;  // Prefab que se va a instanciar al final
    public Transform instantiateLocation;  // Lugar donde se instanciará el prefab
    public GameObject player;             // Referencia al jugador para desactivar su control
    public GameObject trigger;  // Referencia al trigger con el que colisionó el jugador
    public GameObject dialoguePanel;  // Panel que se enciende durante el diálogo

    private int index = 0;                // Índice actual del texto
    private bool isTyping = false;        // Si actualmente está escribiendo el texto
    private Action onTextComplete;        // Evento que se activa cuando el texto está completo
    private PlayerController playerMovementScript;  // Referencia al script de movimiento del jugador
    private bool dialogueStarted = false;  // Controla si el diálogo ha comenzado

    void Start()
    {
        playerMovementScript = player.GetComponent<PlayerController>();
        textDisplay.text = "";            // Iniciar sin texto
    }

    // Método que activa el diálogo
    public void StartDialogue()
    {
        if (!dialogueStarted)  // Solo iniciar una vez
        {
            playerMovementScript.enabled = false;  // Desactivar movimiento del jugador
            dialogueStarted = true;                // Marcar como iniciado
            dialoguePanel.SetActive(true);         // Encender el panel de diálogo
            ShowNextSentence();                    // Comenzar a mostrar los textos
        }
    }

    void Update()
    {
        // Si el jugador presiona espacio y el diálogo ha comenzado
        if (Input.GetKeyDown(KeyCode.Space) && dialogueStarted)
        {
            if (isTyping)
            {
                // Si está escribiendo, mostrar el texto completo inmediatamente
                StopAllCoroutines();
                textDisplay.text = sentences[index];
                isTyping = false;
            }
            else if (!isTyping && textDisplay.text == sentences[index])  // Si el texto ya está completamente mostrado
            {
                // Avanzar al siguiente texto solo si el texto ya se ha mostrado completamente
                ShowNextSentence();
            }
        }
    }

    public void ShowNextSentence()
    {
        if (index < sentences.Length - 1)  // Usar Length - 1 porque index comienza en 0
        {
            index++;  // Avanzar al siguiente índice antes de iniciar la siguiente oración
            StartCoroutine(TypeSentence(sentences[index]));  // Mostrar la nueva oración
        }
        else
        {
            // Cuando todas las frases hayan terminado, instancia el prefab
            prefabToInstantiate.SetActive(true);

            // Reactivar el control del jugador
            playerMovementScript.enabled = true;

            // Desactivar el trigger
            trigger.SetActive(false);

            // Apagar el panel de diálogo
            dialoguePanel.SetActive(false);

            textDisplay.text = "";

            // Finalizar el diálogo
            dialogueStarted = false;
        }
    }

    // Corutina para escribir los caracteres del texto poco a poco
    IEnumerator TypeSentence(string sentence)
    {
        isTyping = true;
        textDisplay.text = "";

        foreach (char letter in sentence.ToCharArray())
        {
            textDisplay.text += letter;
            yield return new WaitForSeconds(typingSpeed);  // Controla la velocidad de escritura
        }

        isTyping = false;
    }

    // Método para asignar el evento de finalización de texto
    public void SetOnTextComplete(Action callback)
    {
        onTextComplete += callback;
    }
}
