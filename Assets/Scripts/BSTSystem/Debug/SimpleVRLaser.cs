using UnityEngine;
using UnityEngine.EventSystems;

// LaserPointer VR simple que actualiza el LineRenderer cada frame
// Reemplazo del LaserPointer.cs del SDK de Oculus que requiere configuracion compleja
// 
// USO:
// 1. Adjuntar a GameObject hijo de RightHandAnchor o LeftHandAnchor
// 2. El GameObject debe tener un LineRenderer
// 3. Configurar maxDistance y colores
// 4. ¡Listo! La linea se dibuja automaticamente
[RequireComponent(typeof(LineRenderer))]
public class SimpleVRLaser : MonoBehaviour
{
    [Header("Configuracion del Rayo")]
    [Tooltip("Distancia maxima del rayo en metros")]
    public float maxDistance = 10f;
    
    [Tooltip("Color del rayo")]
    public Color rayColor = Color.cyan;
    
    [Tooltip("Grosor del rayo en metros")]
    [Range(0.001f, 0.01f)]
    public float rayWidth = 0.002f;
    
    [Header("Configuracion de Hit")]
    [Tooltip("Color del rayo cuando apunta a UI")]
    public Color hitColor = Color.green;
    
    [Tooltip("Cambiar color al apuntar a UI")]
    public bool changeColorOnHit = true;
    
    [Header("Debug")]
    [Tooltip("Mostrar logs de debug")]
    public bool showDebugLogs = false;
    
    [Tooltip("Dibujar rayo en Scene view")]
    public bool drawDebugRay = true;
    
    // Componentes
    private LineRenderer lineRenderer;
    private Transform vrHandTransform;
    
    // Estado
    private bool isHittingUI = false;
    private Vector3 hitPoint;
    
    void Start()
    {
        // Obtener componentes
        lineRenderer = GetComponent<LineRenderer>();
        vrHandTransform = transform;
        
        // Configurar LineRenderer
        ConfigureLineRenderer();
        
        if (showDebugLogs)
        {
            Debug.Log($"✅ SimpleVRLaser inicializado en {gameObject.name}");
            Debug.Log($"   Parent: {transform.parent?.name ?? "NULL"}");
            Debug.Log($"   Max Distance: {maxDistance}m");
        }
    }
    
    void ConfigureLineRenderer()
    {
        if (lineRenderer == null) return;
        
        // Configuracion basica
        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
        lineRenderer.startWidth = rayWidth;
        lineRenderer.endWidth = rayWidth;
        
        // Color
        lineRenderer.startColor = rayColor;
        lineRenderer.endColor = new Color(rayColor.r, rayColor.g, rayColor.b, rayColor.a * 0.5f);
        
        // Material si no tiene uno
        if (lineRenderer.material == null || lineRenderer.material.name.Contains("Default"))
        {
            // Crear material simple
            Material mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = rayColor;
            lineRenderer.material = mat;
        }
        
        // Configuracion de renderizado
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;
        lineRenderer.alignment = LineAlignment.View;
        
        if (showDebugLogs)
        {
            Debug.Log($"✅ LineRenderer configurado:");
            Debug.Log($"   Use World Space: {lineRenderer.useWorldSpace}");
            Debug.Log($"   Position Count: {lineRenderer.positionCount}");
            Debug.Log($"   Width: {lineRenderer.startWidth}");
        }
    }
    
    void Update()
    {
        UpdateLaserRay();
    }
    
    void UpdateLaserRay()
    {
        if (lineRenderer == null || vrHandTransform == null)
        {
            if (showDebugLogs && Time.frameCount % 60 == 0)
            {
                Debug.LogWarning("⚠️ SimpleVRLaser: LineRenderer o Transform es null");
            }
            return;
        }
        
        // Punto de inicio: posicion del mando
        Vector3 startPos = vrHandTransform.position;
        
        // Direccion: hacia adelante del mando
        Vector3 direction = vrHandTransform.forward;
        
        // Punto final por defecto
        Vector3 endPos = startPos + (direction * maxDistance);
        
        // Raycast para detectar UI
        isHittingUI = false;
        Ray ray = new Ray(startPos, direction);
        RaycastHit hit;
        
        // Raycast fisico (para detectar Canvas con Collider)
        if (Physics.Raycast(ray, out hit, maxDistance))
        {
            // Verificar si golpeo un Canvas
            Canvas canvas = hit.collider.GetComponent<Canvas>();
            if (canvas != null || hit.collider.GetComponentInParent<Canvas>() != null)
            {
                endPos = hit.point;
                hitPoint = hit.point;
                isHittingUI = true;
                
                if (showDebugLogs && Time.frameCount % 60 == 0)
                {
                    Debug.Log($"🎯 Laser golpeo: {hit.collider.gameObject.name}");
                    Debug.Log($"   Distancia: {hit.distance:F2}m");
                }
            }
        }
        
        // Actualizar posiciones del LineRenderer
        lineRenderer.SetPosition(0, startPos);
        lineRenderer.SetPosition(1, endPos);
        
        // Cambiar color si esta apuntando a UI
        if (changeColorOnHit)
        {
            if (isHittingUI)
            {
                lineRenderer.startColor = hitColor;
                lineRenderer.endColor = new Color(hitColor.r, hitColor.g, hitColor.b, hitColor.a * 0.5f);
            }
            else
            {
                lineRenderer.startColor = rayColor;
                lineRenderer.endColor = new Color(rayColor.r, rayColor.g, rayColor.b, rayColor.a * 0.5f);
            }
        }
        
        // Debug visual en Scene view
        if (drawDebugRay)
        {
            Color debugColor = isHittingUI ? Color.green : Color.yellow;
            Debug.DrawRay(startPos, direction * maxDistance, debugColor);
        }
    }
    
    // Metodo publico para saber si esta apuntando a UI
    public bool IsHittingUI()
    {
        return isHittingUI;
    }
    
    // Metodo publico para obtener el punto de hit
    public Vector3 GetHitPoint()
    {
        return hitPoint;
    }
    
    void OnDrawGizmos()
    {
        // Dibujar en Scene view (siempre visible)
        if (Application.isPlaying && vrHandTransform != null)
        {
            Gizmos.color = isHittingUI ? Color.green : Color.cyan;
            Gizmos.DrawLine(vrHandTransform.position, vrHandTransform.position + vrHandTransform.forward * maxDistance);
            
            if (isHittingUI)
            {
                Gizmos.DrawWireSphere(hitPoint, 0.02f);
            }
        }
    }
}
