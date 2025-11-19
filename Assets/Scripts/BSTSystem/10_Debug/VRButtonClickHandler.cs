using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Componente que fuerza la interacción de botones VR con raycast desde el mando.
/// Adjuntar a TreeHeightUI (Canvas).
/// </summary>
public class VRButtonClickHandler : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Transform del LaserPointer (RightHandAnchor/UILaserPointer)")]
    public Transform laserPointerTransform;
    
    [Tooltip("Distancia máxima de detección")]
    public float maxDistance = 10f;
    
    [Header("Input")]
    [Tooltip("Botón del mando que activa el click")]
    public OVRInput.Button clickButton = OVRInput.Button.PrimaryIndexTrigger;
    
    [Tooltip("Mando a usar (RTouch = derecho, LTouch = izquierdo)")]
    public OVRInput.Controller controller = OVRInput.Controller.RTouch;
    
    [Header("Debug")]
    public bool showDebugLogs = true;
    
    // Componentes
    private Canvas canvas;
    private GraphicRaycaster graphicRaycaster;
    private OVRRaycaster ovrRaycaster;
    private Button currentHoveredButton = null;
    
    void Start()
    {
        canvas = GetComponent<Canvas>();
        graphicRaycaster = GetComponent<GraphicRaycaster>();
        ovrRaycaster = GetComponent<OVRRaycaster>();
        
        // Buscar LaserPointer automáticamente si no está asignado
        if (laserPointerTransform == null)
        {
            GameObject playerController = GameObject.Find("PlayerController");
            if (playerController != null)
            {
                Transform cameraRig = playerController.transform.Find("OVRCameraRig");
                if (cameraRig != null)
                {
                    Transform trackingSpace = cameraRig.Find("TrackingSpace");
                    if (trackingSpace != null)
                    {
                        Transform rightHand = trackingSpace.Find("RightHandAnchor");
                        if (rightHand != null)
                        {
                            laserPointerTransform = rightHand.Find("UILaserPointer");
                            
                            if (laserPointerTransform != null && showDebugLogs)
                            {
                                Debug.Log($"✅ VRButtonClickHandler: LaserPointer encontrado automáticamente: {laserPointerTransform.name}");
                            }
                        }
                    }
                }
            }
        }
        
        if (laserPointerTransform == null)
        {
            Debug.LogError("❌ VRButtonClickHandler: LaserPointer Transform no asignado y no se pudo encontrar automáticamente!");
            enabled = false;
            return;
        }
        
        if (showDebugLogs)
        {
            Debug.Log($"✅ VRButtonClickHandler inicializado:");
            Debug.Log($"   Canvas: {canvas.name}");
            Debug.Log($"   LaserPointer: {laserPointerTransform.name}");
            Debug.Log($"   Click Button: {clickButton}");
            Debug.Log($"   Controller: {controller}");
        }
    }
    
    void Update()
    {
        if (laserPointerTransform == null) return;
        
        // Detectar botón bajo el rayo
        Button hoveredButton = GetButtonUnderRay();
        
        // Manejo de hover (highlight)
        if (hoveredButton != currentHoveredButton)
        {
            // Dejar de hacer hover en el botón anterior
            if (currentHoveredButton != null)
            {
                OnButtonHoverExit(currentHoveredButton);
            }
            
            // Hacer hover en el nuevo botón
            currentHoveredButton = hoveredButton;
            
            if (currentHoveredButton != null)
            {
                OnButtonHoverEnter(currentHoveredButton);
            }
        }
        
        // Detectar click del Trigger
        if (OVRInput.GetDown(clickButton, controller))
        {
            if (showDebugLogs)
            {
                Debug.Log($"🎮 Trigger presionado en {controller}");
            }
            
            if (currentHoveredButton != null)
            {
                OnButtonClick(currentHoveredButton);
            }
            else
            {
                if (showDebugLogs)
                {
                    Debug.LogWarning("⚠️ Trigger presionado pero no hay botón bajo el rayo");
                }
            }
        }
    }
    
    Button GetButtonUnderRay()
    {
        // Raycast desde el LaserPointer
        Ray ray = new Ray(laserPointerTransform.position, laserPointerTransform.forward);
        RaycastHit hit;
        
        if (Physics.Raycast(ray, out hit, maxDistance))
        {
            // Buscar botón en el objeto golpeado
            Button button = hit.collider.GetComponent<Button>();
            
            if (button == null)
            {
                // Buscar en padres
                button = hit.collider.GetComponentInParent<Button>();
            }
            
            if (button == null)
            {
                // Buscar en hijos
                button = hit.collider.GetComponentInChildren<Button>();
            }
            
            if (button != null && button.interactable)
            {
                if (showDebugLogs && Time.frameCount % 60 == 0)
                {
                    Debug.Log($"🎯 Botón detectado: {button.name}");
                }
                return button;
            }
        }
        
        return null;
    }
    
    void OnButtonHoverEnter(Button button)
    {
        if (showDebugLogs)
        {
            Debug.Log($"👆 Hover ENTER: {button.name}");
        }
        
        // Simular hover usando EventSystem
        ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
    }
    
    void OnButtonHoverExit(Button button)
    {
        if (showDebugLogs)
        {
            Debug.Log($"👆 Hover EXIT: {button.name}");
        }
        
        ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerExitHandler);
    }
    
    void OnButtonClick(Button button)
    {
        if (showDebugLogs)
        {
            Debug.Log($"🖱️ CLICK en botón: {button.name}");
        }
        
        // Simular click usando EventSystem
        PointerEventData pointerData = new PointerEventData(EventSystem.current);
        ExecuteEvents.Execute(button.gameObject, pointerData, ExecuteEvents.pointerClickHandler);
        
        // Llamar directamente al onClick también (por si acaso)
        button.onClick.Invoke();
        
        // Feedback visual (opcional)
        StartCoroutine(ButtonClickFeedback(button));
    }
    
    System.Collections.IEnumerator ButtonClickFeedback(Button button)
    {
        ColorBlock colors = button.colors;
        Color originalColor = colors.normalColor;
        
        // Cambiar a color pressed
        colors.normalColor = colors.pressedColor;
        button.colors = colors;
        
        yield return new WaitForSeconds(0.1f);
        
        // Volver a color original
        colors.normalColor = originalColor;
        button.colors = colors;
    }
    
    void OnDrawGizmos()
    {
        // Dibujar rayo en Scene view
        if (Application.isPlaying && laserPointerTransform != null)
        {
            Gizmos.color = currentHoveredButton != null ? Color.green : Color.yellow;
            Gizmos.DrawRay(laserPointerTransform.position, laserPointerTransform.forward * maxDistance);
            
            if (currentHoveredButton != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(currentHoveredButton.transform.position, 0.05f);
            }
        }
    }
}
