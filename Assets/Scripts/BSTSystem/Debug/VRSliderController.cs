using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Permite controlar un Slider de Unity UI usando el rayo VR del mando Meta Quest
// 
// FUNCIONAMIENTO:
// 1. El usuario apunta al slider con el rayo
// 2. Presiona Grip (dedo medio) para "agarrar" el control
// 3. Mientras mantiene Grip, mueve el rayo horizontalmente
// 4. El handle del slider sigue la posicion del rayo
// 5. Suelta Grip para liberar el control
// 
// INTEGRACION:
// - Requiere: Box Collider en el slider (Is Trigger: true)
// - Requiere: SimpleVRLaser o LaserPointer en el mando
// - Requiere: Slider component de Unity UI
[RequireComponent(typeof(Slider))]
public class VRSliderController : MonoBehaviour
{
    // ============================================================
    // CONFIGURACION (visible en Inspector)
    // ============================================================
    
    [Header("Referencias")]
    [Tooltip("Transform del LaserPointer del mando (se auto-encuentra si no se asigna)")]
    public Transform laserPointerTransform;

    [Header("Configuracion de Input - Sistema Unificado Grip + Trigger")]
    [Tooltip("Boton para 'engage' (activar modo interaccion) - Grip (dedo medio)")]
    public OVRInput.Button engageButton = OVRInput.Button.PrimaryHandTrigger; // Grip
    
    [Tooltip("Boton para agarrar/arrastrar el slider - Trigger (dedo indice)")]
    public OVRInput.Button grabButton = OVRInput.Button.PrimaryIndexTrigger; // Trigger

    [Tooltip("Controlador a usar (derecho por defecto)")]
    public OVRInput.Controller controller = OVRInput.Controller.RTouch;

    [Header("Configuracion de Interaccion")]
    [Tooltip("Distancia maxima del rayo para interactuar")]
    [Range(1f, 20f)]
    public float maxDistance = 10f;

    [Tooltip("¿Cambiar color del slider al hacer hover?")]
    public bool changeColorOnHover = true;

    [Tooltip("Color del slider al hacer hover")]
    public Color hoverColor = new Color(0f, 1f, 1f, 1f); // Cyan

    [Header("Debug")]
    [Tooltip("Mostrar mensajes en consola")]
    public bool showDebugLogs = true;

    // ============================================================
    // VARIABLES PRIVADAS
    // ============================================================
    
    private Slider slider;
    private RectTransform sliderRectTransform;
    private Image sliderBackgroundImage;
    private Color originalColor;
    
    private bool isEngaged = false;    // ¿Grip presionado? (modo engage)
    private bool isGrabbing = false;   // ¿Trigger presionado? (arrastrando)
    private bool isHovering = false;   // ¿Rayo apuntando al slider?

    // ============================================================
    // INICIALIZACION
    // ============================================================

    void Start()
    {
        // Obtener componente Slider
        slider = GetComponent<Slider>();
        if (slider == null)
        {
            Debug.LogError("❌ [VRSliderController] No se encontro componente Slider!");
            enabled = false;
            return;
        }

        sliderRectTransform = slider.GetComponent<RectTransform>();

        // Intentar obtener Image del background para cambiar color
        Transform backgroundTransform = transform.Find("Background");
        if (backgroundTransform != null)
        {
            sliderBackgroundImage = backgroundTransform.GetComponent<Image>();
            if (sliderBackgroundImage != null)
            {
                originalColor = sliderBackgroundImage.color;
            }
        }

        // Auto-encontrar LaserPointer si no esta asignado
        if (laserPointerTransform == null)
        {
            // Buscar en RightHandAnchor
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
                            
                            if (laserPointerTransform != null)
                            {
                                DebugLog($"✅ UILaserPointer encontrado automaticamente");
                            }
                        }
                    }
                }
            }

            if (laserPointerTransform == null)
            {
                Debug.LogWarning("⚠️ [VRSliderController] No se pudo encontrar UILaserPointer automaticamente. Asigna manualmente en Inspector.");
            }
        }

        DebugLog($"🎮 VRSliderController inicializado. Slider value: {slider.value}");
    }

    // ============================================================
    // UPDATE
    // ============================================================

    void Update()
    {
        if (laserPointerTransform == null) return;

        // Detectar hover (rayo apuntando al slider)
        bool currentlyHovering = IsRayHittingSlider();
        
        if (currentlyHovering != isHovering)
        {
            isHovering = currentlyHovering;
            UpdateVisuals();
        }

        // PASO 1: Detectar ENGAGEMENT (Grip presionado)
        HandleEngage();

        // PASO 2: Detectar GRAB (Trigger presionado, solo si engaged)
        HandleGrab();

        // PASO 3: Actualizar slider mientras esta agarrado Y engaged
        if (isGrabbing && isEngaged)
        {
            UpdateSliderValue();
        }
    }

    // ============================================================
    // ENGAGEMENT (Grip Button)
    // ============================================================

    // Maneja el estado de ENGAGEMENT (Grip button)
    // Solo permite interaccion con el slider cuando Grip esta presionado
    void HandleEngage()
    {
        bool gripPressed = OVRInput.Get(engageButton, controller);

        // Activar engagement si Grip esta presionado Y estamos apuntando al slider
        if (gripPressed && isHovering)
        {
            if (!isEngaged)
            {
                isEngaged = true;
                DebugLog($"🔒 Slider ENGAGED (Grip presionado)");
            }
        }
        else
        {
            // Desactivar engagement si soltamos Grip
            if (isEngaged)
            {
                isEngaged = false;
                isGrabbing = false; // Auto-soltar si soltamos Grip
                DebugLog($"🔓 Slider DISENGAGED (Grip soltado)");
            }
        }
    }

    // ============================================================
    // GRAB (Trigger Button)
    // ============================================================

    // Maneja el estado de GRAB (Trigger button)
    // Solo funciona si el slider esta ENGAGED (Grip presionado)
    void HandleGrab()
    {
        bool triggerPressed = OVRInput.Get(grabButton, controller);

        // Solo permitir grab si estamos ENGAGED
        if (isEngaged && triggerPressed && isHovering && !isGrabbing)
        {
            // Comenzar a agarrar
            isGrabbing = true;
            DebugLog($"🤏 Slider GRABBED (Trigger presionado)");
        }
        else if (!triggerPressed && isGrabbing)
        {
            // Soltar
            isGrabbing = false;
            DebugLog($"👋 Slider RELEASED. Valor final: {slider.value:F2}");
        }
    }

    // ============================================================
    // METODOS PRIVADOS
    // ============================================================

    // Verifica si el rayo esta apuntando al slider
    private bool IsRayHittingSlider()
    {
        Ray ray = new Ray(laserPointerTransform.position, laserPointerTransform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxDistance))
        {
            // Verificar si el hit es este slider o un hijo
            if (hit.collider.transform == transform || 
                hit.collider.transform.IsChildOf(transform))
            {
                return true;
            }
        }

        return false;
    }

    // Actualiza el valor del slider segun la posicion del rayo
    private void UpdateSliderValue()
    {
        Ray ray = new Ray(laserPointerTransform.position, laserPointerTransform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxDistance))
        {
            // Verificar que sigue apuntando al slider
            if (hit.collider.transform == transform || 
                hit.collider.transform.IsChildOf(transform))
            {
                // Obtener posicion local del hit en el RectTransform del slider
                Vector2 localPoint;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    sliderRectTransform,
                    RectTransformUtility.WorldToScreenPoint(Camera.main, hit.point),
                    Camera.main,
                    out localPoint
                );

                // Calcular valor normalizado (0-1) segun la posicion horizontal
                Rect rect = sliderRectTransform.rect;
                float normalizedValue = Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x);
                
                // Aplicar limites
                normalizedValue = Mathf.Clamp01(normalizedValue);

                // Convertir a valor del slider (min-max)
                float newValue = Mathf.Lerp(slider.minValue, slider.maxValue, normalizedValue);

                // Aplicar al slider
                slider.value = newValue;
            }
        }
    }

    // Actualiza el aspecto visual segun el estado (hover/normal)
    private void UpdateVisuals()
    {
        if (sliderBackgroundImage == null || !changeColorOnHover) return;

        if (isHovering)
        {
            sliderBackgroundImage.color = hoverColor;
        }
        else
        {
            sliderBackgroundImage.color = originalColor;
        }
    }

    // Metodo auxiliar para logs con prefijo del script
    private void DebugLog(string message)
    {
        if (showDebugLogs)
        {
            Debug.Log($"[VRSliderController] {message}");
        }
    }

    // ============================================================
    // GIZMOS (visualizacion en Scene View)
    // ============================================================

    void OnDrawGizmos()
    {
        if (!Application.isPlaying || sliderRectTransform == null) return;

        // Dibujar bounds del slider en Scene view
        Gizmos.color = isHovering ? Color.cyan : Color.yellow;
        
        Vector3[] corners = new Vector3[4];
        sliderRectTransform.GetWorldCorners(corners);
        
        for (int i = 0; i < 4; i++)
        {
            Gizmos.DrawLine(corners[i], corners[(i + 1) % 4]);
        }

        // Indicador de estado
        if (isGrabbing)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.05f);
        }
    }
}
{
    // ============================================================
    // CONFIGURACIÓN (visible en Inspector)
    // ============================================================
    
    [Header("Referencias")]
    [Tooltip("Transform del LaserPointer del mando (se auto-encuentra si no se asigna)")]
    public Transform laserPointerTransform;

    [Header("Configuración de Input - Sistema Unificado Grip + Trigger")]
    [Tooltip("Botón para 'engage' (activar modo interacción) - Grip (dedo medio)")]
    public OVRInput.Button engageButton = OVRInput.Button.PrimaryHandTrigger; // Grip
    
    [Tooltip("Botón para agarrar/arrastrar el slider - Trigger (dedo índice)")]
    public OVRInput.Button grabButton = OVRInput.Button.PrimaryIndexTrigger; // Trigger

    [Tooltip("Controlador a usar (derecho por defecto)")]
    public OVRInput.Controller controller = OVRInput.Controller.RTouch;

    [Header("Configuración de Interacción")]
    [Tooltip("Distancia máxima del rayo para interactuar")]
    [Range(1f, 20f)]
    public float maxDistance = 10f;

    [Tooltip("¿Cambiar color del slider al hacer hover?")]
    public bool changeColorOnHover = true;

    [Tooltip("Color del slider al hacer hover")]
    public Color hoverColor = new Color(0f, 1f, 1f, 1f); // Cyan

    [Header("Debug")]
    [Tooltip("Mostrar mensajes en consola")]
    public bool showDebugLogs = true;

    // ============================================================
    // VARIABLES PRIVADAS
    // ============================================================
    
    private Slider slider;
    private RectTransform sliderRectTransform;
    private Image sliderBackgroundImage;
    private Color originalColor;
    
    private bool isEngaged = false;    // ¿Grip presionado? (modo engage)
    private bool isGrabbing = false;   // ¿Trigger presionado? (arrastrando)
    private bool isHovering = false;   // ¿Rayo apuntando al slider?

    // ============================================================
    // INICIALIZACIÓN
    // ============================================================

    void Start()
    {
        // Obtener componente Slider
        slider = GetComponent<Slider>();
        if (slider == null)
        {
            Debug.LogError("❌ [VRSliderController] No se encontró componente Slider!");
            enabled = false;
            return;
        }

        sliderRectTransform = slider.GetComponent<RectTransform>();

        // Intentar obtener Image del background para cambiar color
        Transform backgroundTransform = transform.Find("Background");
        if (backgroundTransform != null)
        {
            sliderBackgroundImage = backgroundTransform.GetComponent<Image>();
            if (sliderBackgroundImage != null)
            {
                originalColor = sliderBackgroundImage.color;
            }
        }

        // Auto-encontrar LaserPointer si no está asignado
        if (laserPointerTransform == null)
        {
            // Buscar en RightHandAnchor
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
                            
                            if (laserPointerTransform != null)
                            {
                                DebugLog($"✅ UILaserPointer encontrado automáticamente");
                            }
                        }
                    }
                }
            }

            if (laserPointerTransform == null)
            {
                Debug.LogWarning("⚠️ [VRSliderController] No se pudo encontrar UILaserPointer automáticamente. Asigna manualmente en Inspector.");
            }
        }

        DebugLog($"🎮 VRSliderController inicializado. Slider value: {slider.value}");
    }

    // ============================================================
    // UPDATE
    // ============================================================

    void Update()
    {
        if (laserPointerTransform == null) return;

        // Detectar hover (rayo apuntando al slider)
        bool currentlyHovering = IsRayHittingSlider();
        
        if (currentlyHovering != isHovering)
        {
            isHovering = currentlyHovering;
            UpdateVisuals();
        }

        // PASO 1: Detectar ENGAGEMENT (Grip presionado)
        HandleEngage();

        // PASO 2: Detectar GRAB (Trigger presionado, solo si engaged)
        HandleGrab();

        // PASO 3: Actualizar slider mientras está agarrado Y engaged
        if (isGrabbing && isEngaged)
        {
            UpdateSliderValue();
        }
    }

    // ============================================================
    // ENGAGEMENT (Grip Button)
    // ============================================================

    /// <summary>
    /// Maneja el estado de ENGAGEMENT (Grip button).
    /// Solo permite interacción con el slider cuando Grip está presionado.
    /// </summary>
    void HandleEngage()
    {
        bool gripPressed = OVRInput.Get(engageButton, controller);

        // Activar engagement si Grip está presionado Y estamos apuntando al slider
        if (gripPressed && isHovering)
        {
            if (!isEngaged)
            {
                isEngaged = true;
                DebugLog($"🔒 Slider ENGAGED (Grip presionado)");
            }
        }
        else
        {
            // Desactivar engagement si soltamos Grip
            if (isEngaged)
            {
                isEngaged = false;
                isGrabbing = false; // Auto-soltar si soltamos Grip
                DebugLog($"� Slider DISENGAGED (Grip soltado)");
            }
        }
    }

    // ============================================================
    // GRAB (Trigger Button)
    // ============================================================

    /// <summary>
    /// Maneja el estado de GRAB (Trigger button).
    /// Solo funciona si el slider está ENGAGED (Grip presionado).
    /// </summary>
    void HandleGrab()
    {
        bool triggerPressed = OVRInput.Get(grabButton, controller);

        // Solo permitir grab si estamos ENGAGED
        if (isEngaged && triggerPressed && isHovering && !isGrabbing)
        {
            // Comenzar a agarrar
            isGrabbing = true;
            DebugLog($"🤏 Slider GRABBED (Trigger presionado)");
        }
        else if (!triggerPressed && isGrabbing)
        {
            // Soltar
            isGrabbing = false;
            DebugLog($"👋 Slider RELEASED. Valor final: {slider.value:F2}");
        }
    }

    // ============================================================
    // MÉTODOS PRIVADOS
    // ============================================================

    /// <summary>
    /// Verifica si el rayo está apuntando al slider.
    /// </summary>
    private bool IsRayHittingSlider()
    {
        Ray ray = new Ray(laserPointerTransform.position, laserPointerTransform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxDistance))
        {
            // Verificar si el hit es este slider o un hijo
            if (hit.collider.transform == transform || 
                hit.collider.transform.IsChildOf(transform))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Actualiza el valor del slider según la posición del rayo.
    /// </summary>
    private void UpdateSliderValue()
    {
        Ray ray = new Ray(laserPointerTransform.position, laserPointerTransform.forward);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxDistance))
        {
            // Verificar que sigue apuntando al slider
            if (hit.collider.transform == transform || 
                hit.collider.transform.IsChildOf(transform))
            {
                // Obtener posición local del hit en el RectTransform del slider
                Vector2 localPoint;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    sliderRectTransform,
                    RectTransformUtility.WorldToScreenPoint(Camera.main, hit.point),
                    Camera.main,
                    out localPoint
                );

                // Calcular valor normalizado (0-1) según la posición horizontal
                Rect rect = sliderRectTransform.rect;
                float normalizedValue = Mathf.InverseLerp(rect.xMin, rect.xMax, localPoint.x);
                
                // Aplicar límites
                normalizedValue = Mathf.Clamp01(normalizedValue);

                // Convertir a valor del slider (min-max)
                float newValue = Mathf.Lerp(slider.minValue, slider.maxValue, normalizedValue);

                // Aplicar al slider
                slider.value = newValue;
            }
        }
    }

    /// <summary>
    /// Actualiza el aspecto visual según el estado (hover/normal).
    /// </summary>
    private void UpdateVisuals()
    {
        if (sliderBackgroundImage == null || !changeColorOnHover) return;

        if (isHovering)
        {
            sliderBackgroundImage.color = hoverColor;
        }
        else
        {
            sliderBackgroundImage.color = originalColor;
        }
    }

    /// <summary>
    /// Método auxiliar para logs con prefijo del script.
    /// </summary>
    private void DebugLog(string message)
    {
        if (showDebugLogs)
        {
            Debug.Log($"[VRSliderController] {message}");
        }
    }

    // ============================================================
    // GIZMOS (visualización en Scene View)
    // ============================================================

    void OnDrawGizmos()
    {
        if (!Application.isPlaying || sliderRectTransform == null) return;

        // Dibujar bounds del slider en Scene view
        Gizmos.color = isHovering ? Color.cyan : Color.yellow;
        
        Vector3[] corners = new Vector3[4];
        sliderRectTransform.GetWorldCorners(corners);
        
        for (int i = 0; i < 4; i++)
        {
            Gizmos.DrawLine(corners[i], corners[(i + 1) % 4]);
        }

        // Indicador de estado
        if (isGrabbing)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, 0.05f);
        }
    }
}
