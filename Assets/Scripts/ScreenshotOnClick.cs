using System;
using System.IO;
using UnityEngine;

public class ScreenshotOnClick : MonoBehaviour
{
    // Tecla o botón del ratón para tomar la captura
    [SerializeField] private KeyCode captureKey = KeyCode.Mouse0;

    void Update()
    {
        // Detectar click (botón izquierdo del ratón)
        if (Input.GetKeyDown(captureKey))
        {
            TakeScreenshot();
        }
    }

    void TakeScreenshot()
    {
        // Crear nombre único con fecha y hora
        string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        string fileName = "Captura_" + timestamp + ".png";

        // Ruta del escritorio del usuario
        string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string fullPath = Path.Combine(desktopPath, fileName);

        // Captura de pantalla del Game View
        ScreenCapture.CaptureScreenshot(fullPath);

        Debug.Log($"Captura guardada en: {fullPath}");
    }
}
