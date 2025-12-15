using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float mouseSensitivity = 100f;
    public Transform cameraTransform;
    public Rigidbody playerRigidbody;
    public Transform objectPickupLocation;
    public TextMeshProUGUI interactMessage;
    public LayerMask interactableLayer;
    public AudioSource audioSource;
    public AudioClip audioClip;
    public GameObject SakuraParticle;
    public GameObject HeartParticle;

    private float xRotation = 0f;
    private GameObject objectToPickup;
    private ObjectInteractableDialogue dialogue; // Referencia al di�logo

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        interactMessage.text = "";
    }

    void Update()
    {
        RotateCamera();
        MovePlayer();
        CheckForInteractable();
    }

    void RotateCamera()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        transform.Rotate(Vector3.up * mouseX);
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);
        cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }

    void MovePlayer()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector3 moveDirection = (cameraTransform.forward * vertical + cameraTransform.right * horizontal).normalized;
        moveDirection.y = 0f;
        playerRigidbody.MovePosition(playerRigidbody.position + moveDirection * moveSpeed * Time.deltaTime);
    }

    void CheckForInteractable()
    {
        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 3f, interactableLayer))
        {
            if (hit.collider.CompareTag("bouquet"))
            {
                objectToPickup = hit.collider.gameObject;
                interactMessage.text = "Press E to pick up the bouquet";

                if (Input.GetKeyDown(KeyCode.E))
                {
                    audioSource.clip = audioClip;
                    audioSource.Play();
                    PickupObject();
                }
            }
        }
        else
        {
            objectToPickup = null;
            interactMessage.text = "";
        }
    }

    void PickupObject()
    {
        if (objectToPickup != null)
        {
            // Obtener el script de di�logo
            dialogue = objectToPickup.GetComponent<ObjectInteractableDialogue>();

            SakuraParticle.gameObject.SetActive(false);
            HeartParticle.gameObject.SetActive(true);
            objectToPickup.transform.SetParent(objectPickupLocation);
            objectToPickup.transform.position = objectPickupLocation.position;
            objectToPickup.transform.rotation = objectPickupLocation.rotation;
            objectToPickup.GetComponent<Collider>().isTrigger = true;
            objectToPickup.GetComponent<Rigidbody>().isKinematic = true;

            BouquetRotation rotatingScript = objectToPickup.GetComponent<BouquetRotation>();
            if (rotatingScript != null)
            {
                rotatingScript.enabled = false;
            }

            interactMessage.text = "";  // Borrar el mensaje de interactuar

            // Iniciar el di�logo si existe
            if (dialogue != null)
            {
                dialogue.StartDialogue();
            }
        }
    }
}
