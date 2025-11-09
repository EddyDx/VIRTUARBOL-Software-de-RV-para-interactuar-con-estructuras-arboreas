using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Script de diagnostico para VR UI interaction
// Adjuntar a EventSystem para ver logs de debugging
public class VRUIDebugger : MonoBehaviour
{
    [Header("Referencias para verificar")]
    public Transform rightHandAnchor;
    public Transform laserPointer;
    public Canvas targetCanvas;
    
    [Header("Debug Visual")]
    public bool showDebugRays = true;
    public Color rayColor = Color.yellow;
    
    private OVRInputModule ovrInputModule;
    
    void Start()
    {
        ovrInputModule = GetComponent<OVRInputModule>();
        
        if (ovrInputModule == null)
        {
            Debug.LogError("❌ VRUIDebugger: No se encontro OVRInputModule en EventSystem!");
        }
        else
        {
            Debug.Log("✅ VRUIDebugger: OVRInputModule encontrado.");
        }
        
        // Buscar automaticamente el RightHandAnchor si no esta asignado
        if (rightHandAnchor == null)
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
                        rightHandAnchor = trackingSpace.Find("RightHandAnchor");
                        if (rightHandAnchor != null)
                        {
                            Debug.Log($"✅ RightHandAnchor encontrado: {rightHandAnchor.name}");
                            
                            // Buscar LaserPointer
                            laserPointer = rightHandAnchor.Find("UILaserPointer");
                            if (laserPointer != null)
                            {
                                Debug.Log($"✅ UILaserPointer encontrado: {laserPointer.name}");
                                
                                // Verificar componentes
                                // Buscar componentes: LineRenderer y SimpleVRLaser (o LaserPointer SDK)
                                LineRenderer lr = laserPointer.GetComponent<LineRenderer>();
                                SimpleVRLaser svl = laserPointer.GetComponent<SimpleVRLaser>();
                                LaserPointer lp = laserPointer.GetComponent<LaserPointer>();
                                
                                if (lr != null)
                                {
                                    Debug.Log($"✅ LineRenderer encontrado. Use World Space: {lr.useWorldSpace}");
                                    Debug.Log($"   Positions: {lr.positionCount}, Width: {lr.startWidth}");
                                    Debug.Log($"   Enabled: {lr.enabled}");
                                }
                                else
                                {
                                    Debug.LogError("❌ LineRenderer NO encontrado en UILaserPointer!");
                                }
                                
                                // Verificar que tipo de laser esta usando
                                if (svl != null)
                                {
                                    Debug.Log($"✅ SimpleVRLaser component encontrado (Custom Implementation)");
                                    Debug.Log($"   Max Distance: {svl.maxDistance}, Ray Color: {svl.rayColor}");
                                }
                                else if (lp != null)
                                {
                                    Debug.Log($"✅ LaserPointer component encontrado (SDK). Max Length: {lp.maxLength}");
                                }
                                else
                                {
                                    Debug.LogWarning("⚠️ Ni SimpleVRLaser ni LaserPointer encontrados en UILaserPointer!");
                                    Debug.LogWarning("   Asegurate de tener uno de los dos componentes.");
                                }
                            }
                            else
                            {
                                Debug.LogError("❌ UILaserPointer NO encontrado como hijo de RightHandAnchor!");
                            }
                        }
                    }
                }
            }
        }
        
        // Buscar Canvas si no esta asignado
        if (targetCanvas == null)
        {
            GameObject canvasObj = GameObject.Find("TreeHeightUI");
            if (canvasObj != null)
            {
                targetCanvas = canvasObj.GetComponent<Canvas>();
                if (targetCanvas != null)
                {
                    Debug.Log($"✅ Canvas encontrado: {targetCanvas.name}");
                    Debug.Log($"   Render Mode: {targetCanvas.renderMode}");
                    
                    OVRRaycaster raycaster = targetCanvas.GetComponent<OVRRaycaster>();
                    if (raycaster != null)
                    {
                        Debug.Log($"✅ OVRRaycaster encontrado");
                        // No podemos acceder a Pointer directamente, es privado
                    }
                    else
                    {
                        Debug.LogError("❌ OVRRaycaster NO encontrado en Canvas!");
                    }
                }
            }
        }
    }
    
    void Update()
    {
        // Test 1: Detectar input del Trigger
        if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch))
        {
            Debug.Log("🎮 TRIGGER DERECHO PRESIONADO!");
            
            // Verificar posicion del mando
            if (rightHandAnchor != null)
            {
                Debug.Log($"   Posicion mando: {rightHandAnchor.position}");
                Debug.Log($"   Rotacion mando: {rightHandAnchor.rotation.eulerAngles}");
            }
            
            // Verificar EventSystem
            if (EventSystem.current != null)
            {
                GameObject selected = EventSystem.current.currentSelectedGameObject;
                if (selected != null)
                {
                    Debug.Log($"✅ EventSystem tiene objeto seleccionado: {selected.name}");
                }
                else
                {
                    Debug.LogWarning("⚠️ EventSystem NO tiene objeto seleccionado (currentSelectedGameObject es null)");
                }
            }
            else
            {
                Debug.LogError("❌ EventSystem.current es NULL!");
            }
        }
        
        // Test 2: Verificar LineRenderer activo y posiciones
        if (laserPointer != null && showDebugRays)
        {
            LineRenderer lr = laserPointer.GetComponent<LineRenderer>();
            if (lr != null && lr.enabled)
            {
                if (lr.positionCount >= 2)
                {
                    Vector3 start = lr.GetPosition(0);
                    Vector3 end = lr.GetPosition(1);
                    
                    // Dibujar rayo de debug (visible en Scene view)
                    Debug.DrawLine(start, end, rayColor);
                    
                    // Log cada 2 segundos
                    if (Time.frameCount % 120 == 0)
                    {
                        Debug.Log($"📍 LineRenderer Positions:");
                        Debug.Log($"   Start: {start}");
                        Debug.Log($"   End: {end}");
                        Debug.Log($"   Distance: {Vector3.Distance(start, end)}m");
                    }
                }
            }
        }
        
        // Test 3: Raycast manual desde el mando
        if (rightHandAnchor != null && Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log("🔍 RAYCAST MANUAL desde RightHandAnchor:");
            
            Ray ray = new Ray(rightHandAnchor.position, rightHandAnchor.forward);
            RaycastHit hit;
            
            if (Physics.Raycast(ray, out hit, 10f))
            {
                Debug.Log($"✅ Raycast HIT: {hit.collider.gameObject.name}");
                Debug.Log($"   Distancia: {hit.distance}m");
                Debug.Log($"   Punto: {hit.point}");
            }
            else
            {
                Debug.LogWarning("⚠️ Raycast NO golpeo nada en 10m");
            }
            
            // Raycast especifico para UI
            if (targetCanvas != null)
            {
                GraphicRaycaster gr = targetCanvas.GetComponent<GraphicRaycaster>();
                OVRRaycaster ovr = targetCanvas.GetComponent<OVRRaycaster>();
                
                if (gr != null)
                {
                    Debug.Log($"   Canvas tiene GraphicRaycaster (deberia ser OVRRaycaster)");
                }
                if (ovr != null)
                {
                    Debug.Log($"✅ Canvas tiene OVRRaycaster correcto");
                }
            }
        }
    }
    
    void OnGUI()
    {
        // HUD en pantalla para ver info en VR
        GUILayout.BeginArea(new Rect(10, 10, 400, 300));
        GUILayout.Label("=== VR UI DEBUGGER ===");
        
        if (rightHandAnchor != null)
        {
            GUILayout.Label($"✅ RightHandAnchor: OK");
            GUILayout.Label($"   Pos: {rightHandAnchor.position}");
        }
        else
        {
            GUILayout.Label("❌ RightHandAnchor: NULL");
        }
        
        if (laserPointer != null)
        {
            GUILayout.Label($"✅ LaserPointer: OK");
            
            LineRenderer lr = laserPointer.GetComponent<LineRenderer>();
            if (lr != null)
            {
                GUILayout.Label($"   LineRenderer: {(lr.enabled ? "Enabled" : "DISABLED")}");
                GUILayout.Label($"   Positions: {lr.positionCount}");
            }
        }
        else
        {
            GUILayout.Label("❌ LaserPointer: NULL");
        }
        
        if (EventSystem.current != null)
        {
            GUILayout.Label($"✅ EventSystem: OK");
        }
        else
        {
            GUILayout.Label("❌ EventSystem: NULL");
        }
        
        GUILayout.Label("\nPresiona SPACE para raycast manual");
        GUILayout.Label("Presiona Trigger para test input");
        
        GUILayout.EndArea();
    }
}
{
    [Header("Referencias para verificar")]
    public Transform rightHandAnchor;
    public Transform laserPointer;
    public Canvas targetCanvas;
    
    [Header("Debug Visual")]
    public bool showDebugRays = true;
    public Color rayColor = Color.yellow;
    
    private OVRInputModule ovrInputModule;
    
    void Start()
    {
        ovrInputModule = GetComponent<OVRInputModule>();
        
        if (ovrInputModule == null)
        {
            Debug.LogError("❌ VRUIDebugger: No se encontró OVRInputModule en EventSystem!");
        }
        else
        {
            Debug.Log("✅ VRUIDebugger: OVRInputModule encontrado.");
        }
        
        // Buscar automáticamente el RightHandAnchor si no está asignado
        if (rightHandAnchor == null)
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
                        rightHandAnchor = trackingSpace.Find("RightHandAnchor");
                        if (rightHandAnchor != null)
                        {
                            Debug.Log($"✅ RightHandAnchor encontrado: {rightHandAnchor.name}");
                            
                            // Buscar LaserPointer
                            laserPointer = rightHandAnchor.Find("UILaserPointer");
                            if (laserPointer != null)
                            {
                                Debug.Log($"✅ UILaserPointer encontrado: {laserPointer.name}");
                                
                                // Verificar componentes
                                // Buscar componentes: LineRenderer y SimpleVRLaser (o LaserPointer SDK)
                                LineRenderer lr = laserPointer.GetComponent<LineRenderer>();
                                SimpleVRLaser svl = laserPointer.GetComponent<SimpleVRLaser>();
                                LaserPointer lp = laserPointer.GetComponent<LaserPointer>();
                                
                                if (lr != null)
                                {
                                    Debug.Log($"✅ LineRenderer encontrado. Use World Space: {lr.useWorldSpace}");
                                    Debug.Log($"   Positions: {lr.positionCount}, Width: {lr.startWidth}");
                                    Debug.Log($"   Enabled: {lr.enabled}");
                                }
                                else
                                {
                                    Debug.LogError("❌ LineRenderer NO encontrado en UILaserPointer!");
                                }
                                
                                // Verificar qué tipo de laser está usando
                                if (svl != null)
                                {
                                    Debug.Log($"✅ SimpleVRLaser component encontrado (Custom Implementation)");
                                    Debug.Log($"   Max Distance: {svl.maxDistance}, Ray Color: {svl.rayColor}");
                                }
                                else if (lp != null)
                                {
                                    Debug.Log($"✅ LaserPointer component encontrado (SDK). Max Length: {lp.maxLength}");
                                }
                                else
                                {
                                    Debug.LogWarning("⚠️ Ni SimpleVRLaser ni LaserPointer encontrados en UILaserPointer!");
                                    Debug.LogWarning("   Asegúrate de tener uno de los dos componentes.");
                                }
                            }
                            else
                            {
                                Debug.LogError("❌ UILaserPointer NO encontrado como hijo de RightHandAnchor!");
                            }
                        }
                    }
                }
            }
        }
        
        // Buscar Canvas si no está asignado
        if (targetCanvas == null)
        {
            GameObject canvasObj = GameObject.Find("TreeHeightUI");
            if (canvasObj != null)
            {
                targetCanvas = canvasObj.GetComponent<Canvas>();
                if (targetCanvas != null)
                {
                    Debug.Log($"✅ Canvas encontrado: {targetCanvas.name}");
                    Debug.Log($"   Render Mode: {targetCanvas.renderMode}");
                    
                    OVRRaycaster raycaster = targetCanvas.GetComponent<OVRRaycaster>();
                    if (raycaster != null)
                    {
                        Debug.Log($"✅ OVRRaycaster encontrado");
                        // No podemos acceder a Pointer directamente, es privado
                    }
                    else
                    {
                        Debug.LogError("❌ OVRRaycaster NO encontrado en Canvas!");
                    }
                }
            }
        }
    }
    
    void Update()
    {
        // Test 1: Detectar input del Trigger
        if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch))
        {
            Debug.Log("🎮 TRIGGER DERECHO PRESIONADO!");
            
            // Verificar posición del mando
            if (rightHandAnchor != null)
            {
                Debug.Log($"   Posición mando: {rightHandAnchor.position}");
                Debug.Log($"   Rotación mando: {rightHandAnchor.rotation.eulerAngles}");
            }
            
            // Verificar EventSystem
            if (EventSystem.current != null)
            {
                GameObject selected = EventSystem.current.currentSelectedGameObject;
                if (selected != null)
                {
                    Debug.Log($"✅ EventSystem tiene objeto seleccionado: {selected.name}");
                }
                else
                {
                    Debug.LogWarning("⚠️ EventSystem NO tiene objeto seleccionado (currentSelectedGameObject es null)");
                }
            }
            else
            {
                Debug.LogError("❌ EventSystem.current es NULL!");
            }
        }
        
        // Test 2: Verificar LineRenderer activo y posiciones
        if (laserPointer != null && showDebugRays)
        {
            LineRenderer lr = laserPointer.GetComponent<LineRenderer>();
            if (lr != null && lr.enabled)
            {
                if (lr.positionCount >= 2)
                {
                    Vector3 start = lr.GetPosition(0);
                    Vector3 end = lr.GetPosition(1);
                    
                    // Dibujar rayo de debug (visible en Scene view)
                    Debug.DrawLine(start, end, rayColor);
                    
                    // Log cada 2 segundos
                    if (Time.frameCount % 120 == 0)
                    {
                        Debug.Log($"📍 LineRenderer Positions:");
                        Debug.Log($"   Start: {start}");
                        Debug.Log($"   End: {end}");
                        Debug.Log($"   Distance: {Vector3.Distance(start, end)}m");
                    }
                }
            }
        }
        
        // Test 3: Raycast manual desde el mando
        if (rightHandAnchor != null && Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log("🔍 RAYCAST MANUAL desde RightHandAnchor:");
            
            Ray ray = new Ray(rightHandAnchor.position, rightHandAnchor.forward);
            RaycastHit hit;
            
            if (Physics.Raycast(ray, out hit, 10f))
            {
                Debug.Log($"✅ Raycast HIT: {hit.collider.gameObject.name}");
                Debug.Log($"   Distancia: {hit.distance}m");
                Debug.Log($"   Punto: {hit.point}");
            }
            else
            {
                Debug.LogWarning("⚠️ Raycast NO golpeó nada en 10m");
            }
            
            // Raycast específico para UI
            if (targetCanvas != null)
            {
                GraphicRaycaster gr = targetCanvas.GetComponent<GraphicRaycaster>();
                OVRRaycaster ovr = targetCanvas.GetComponent<OVRRaycaster>();
                
                if (gr != null)
                {
                    Debug.Log($"   Canvas tiene GraphicRaycaster (debería ser OVRRaycaster)");
                }
                if (ovr != null)
                {
                    Debug.Log($"✅ Canvas tiene OVRRaycaster correcto");
                }
            }
        }
    }
    
    void OnGUI()
    {
        // HUD en pantalla para ver info en VR
        GUILayout.BeginArea(new Rect(10, 10, 400, 300));
        GUILayout.Label("=== VR UI DEBUGGER ===");
        
        if (rightHandAnchor != null)
        {
            GUILayout.Label($"✅ RightHandAnchor: OK");
            GUILayout.Label($"   Pos: {rightHandAnchor.position}");
        }
        else
        {
            GUILayout.Label("❌ RightHandAnchor: NULL");
        }
        
        if (laserPointer != null)
        {
            GUILayout.Label($"✅ LaserPointer: OK");
            
            LineRenderer lr = laserPointer.GetComponent<LineRenderer>();
            if (lr != null)
            {
                GUILayout.Label($"   LineRenderer: {(lr.enabled ? "Enabled" : "DISABLED")}");
                GUILayout.Label($"   Positions: {lr.positionCount}");
            }
        }
        else
        {
            GUILayout.Label("❌ LaserPointer: NULL");
        }
        
        if (EventSystem.current != null)
        {
            GUILayout.Label($"✅ EventSystem: OK");
        }
        else
        {
            GUILayout.Label("❌ EventSystem: NULL");
        }
        
        GUILayout.Label("\nPresiona SPACE para raycast manual");
        GUILayout.Label("Presiona Trigger para test input");
        
        GUILayout.EndArea();
    }
}
