using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BSTSimulatorControls : MonoBehaviour
{
    [Header("Simulator Help")]
    [TextArea(10, 15)]
    public string instructions = @"CONTROLES DEL SIMULADOR BST:

🎮 CONTROLES:
- MOUSE: Apuntar y seleccionar
- CLICK IZQUIERDO: Agarrar/Soltar nodos
- WASD: Mover cámara
- MOUSE DERECHO: Rotar vista
- SCROLL: Zoom
- ESC: Salir

🎯 CÓMO JUGAR:
1. Al iniciar aparece el nodo raíz (50)
2. Aparece un nuevo nodo para colocar
3. Haz CLICK en el nodo para agarrarlo
4. Mueve el mouse hacia una zona verde válida
5. SUELTA el nodo en la posición correcta
6. Repite hasta completar el árbol

🌳 REGLAS BST:
- Izquierda: números MENORES que el padre
- Derecha: números MAYORES que el padre
- Verde = posición válida
- Rojo = posición inválida

¡Buena suerte construyendo tu BST!";

    void Start()
    {
        Debug.Log("=== CONTROLES BST SIMULATOR ===");
        Debug.Log("Mouse Click: Agarrar/Soltar nodos");
        Debug.Log("WASD: Mover cámara");
        Debug.Log("Mouse derecho: Rotar vista");
        Debug.Log("===============================");
        
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        HandleCameraControls();
        
        if (Input.GetKeyDown(KeyCode.H))
        {
            Debug.Log(instructions);
        }
        
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Application.Quit();
        }
    }

    void HandleCameraControls()
    {
        if (Camera.main != null)
        {
            float moveSpeed = 5f * Time.deltaTime;
            float rotSpeed = 2f;
            
            Vector3 move = Vector3.zero;
            if (Input.GetKey(KeyCode.W)) move += Camera.main.transform.forward;
            if (Input.GetKey(KeyCode.S)) move -= Camera.main.transform.forward;
            if (Input.GetKey(KeyCode.A)) move -= Camera.main.transform.right;
            if (Input.GetKey(KeyCode.D)) move += Camera.main.transform.right;
            
            Camera.main.transform.position += move * moveSpeed;
            
            if (Input.GetMouseButton(1))
            {
                float mouseX = Input.GetAxis("Mouse X") * rotSpeed;
                float mouseY = Input.GetAxis("Mouse Y") * rotSpeed;
                
                Camera.main.transform.Rotate(-mouseY, mouseX, 0);
            }
            
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            Camera.main.transform.position += Camera.main.transform.forward * scroll * 2f;
        }
    }

    void OnGUI()
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 16;
        style.normal.textColor = Color.white;
        
        GUI.Label(new Rect(10, 10, 300, 100), "CLICK en nodos para agarrar\nWASD: mover cámara\nH: ayuda", style);
        
        BSTManager manager = FindObjectOfType<BSTManager>();
        if (manager != null)
        {
            string status = $"Puntaje: {manager.correctPlacements}/{manager.totalAttempts}";
            GUI.Label(new Rect(10, 120, 200, 30), status, style);
        }
    }
}