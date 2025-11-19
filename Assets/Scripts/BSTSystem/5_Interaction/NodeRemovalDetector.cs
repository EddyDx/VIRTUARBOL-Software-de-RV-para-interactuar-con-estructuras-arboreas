using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using OculusSampleFramework; // Para DistanceGrabbable

// FASE 3 - TAREA 3.2: Sistema de deteccion de eliminacion VR de nodos BST.
// 
// PROPOSITO:
// Detectar cuando el usuario saca un nodo colocado del arbol para eliminarlo.
// Si el nodo se aleja mas de X metros de su PlacementZone → activar eliminacion.
// 
// MECANICA VR:
// 1. Usuario agarra nodo ya colocado en el arbol
// 2. Lo arrastra lejos de su posicion (>0.5m)
// 3. Sistema detecta distancia y confirma eliminacion
// 4. Ejecuta BSTDeletionAlgorithm
// 5. Destruye GameObject visual
// 6. Actualiza conexiones
// 
// COMPONENTES REQUERIDOS:
// - BSTNodeVisual (para detectar agarre)
// - OVRGrabbable (sistema de agarre VR)
// 
[RequireComponent(typeof(BSTNodeVisual))]
public class NodeRemovalDetector : MonoBehaviour
{
    // ============================================================
    // CONFIGURACION
    // ============================================================
    
    [Header("Deteccion de Eliminacion")]
    [Tooltip("Distancia minima para activar eliminacion (metros)")]
    [Range(0.3f, 2f)]
    public float removalDistanceThreshold = 0.5f;
    
    [Tooltip("Tiempo que debe estar fuera del rango antes de eliminar (segundos)")]
    [Range(0f, 2f)]
    public float removalDelayTime = 0.3f;
    
    [Tooltip("¿Activar sistema de eliminacion por distancia?")]
    public bool enableRemovalDetection = true;
    
    [Header("Feedback Visual")]
    [Tooltip("¿Mostrar indicador visual cuando nodo esta en zona de eliminacion?")]
    public bool showRemovalIndicator = true;
    
    [Tooltip("Color del nodo cuando esta en zona de eliminacion")]
    public Color removalWarningColor = new Color(1f, 0.5f, 0f, 1f); // Naranja
    
    [Header("Referencias")]
    [Tooltip("Referencia al BSTTreeManager de la escena")]
    public BSTTreeManager treeManager;
    
    [Tooltip("Referencia al nodo logico BSTNode")]
    public BSTNode logicalNode;
    
    [Header("Debug")]
    [Tooltip("Mostrar logs detallados de depuracion")]
    public bool enableDebugLogs = true;
    
    // ============================================================
    // ESTADO INTERNO
    // ============================================================
    
    // Referencia al componente visual
    private BSTNodeVisual nodeVisual;
    
    // Referencia al DistanceGrabbable (sistema de agarre VR actual)
    private DistanceGrabbable distanceGrabbable;
    
    // Posicion original del nodo (su PlacementZone)
    private Vector3 originalPosition;
    
    // ¿El nodo esta siendo agarrado actualmente?
    private bool isGrabbed = false;
    
    // ¿El nodo esta en zona de eliminacion?
    private bool isInRemovalZone = false;
    
    // Tiempo acumulado en zona de eliminacion
    private float timeInRemovalZone = 0f;
    
    // ¿Ya se inicio el proceso de eliminacion?
    private bool removalTriggered = false;
    
    // Material original del nodo (para restaurar)
    private Material originalMaterial;
    
    // Renderer del nodo visual
    private Renderer nodeRenderer;
    
    // Variable para detectar cambios en enableRemovalDetection durante runtime
    private bool wasRemovalDetectionEnabled = false;
    
    // ============================================================
    // INICIALIZACION
    // ============================================================
    
    void Awake()
    {
        // Obtener componentes
        nodeVisual = GetComponent<BSTNodeVisual>();
        distanceGrabbable = GetComponent<DistanceGrabbable>();
        
        if (nodeVisual == null)
        {
            Debug.LogError("❌ NodeRemovalDetector requiere BSTNodeVisual");
            enabled = false;
            return;
        }
        
        // Obtener renderer para cambios visuales
        nodeRenderer = GetComponent<Renderer>();
        if (nodeRenderer != null)
        {
            originalMaterial = nodeRenderer.material;
        }
    }
    
    void Start()
    {
        // Buscar TreeManager si no esta asignado
        if (treeManager == null)
        {
            treeManager = FindObjectOfType<BSTTreeManager>();
            if (treeManager == null)
            {
                Debug.LogWarning("⚠️ NodeRemovalDetector no encontro BSTTreeManager en escena");
            }
        }
        
        // Obtener nodo logico desde BSTNodeVisual
        if (logicalNode == null && nodeVisual != null)
        {
            logicalNode = nodeVisual.logicNode;
        }
        
        // Guardar posicion original
        if (logicalNode != null)
        {
            originalPosition = logicalNode.targetPosition;
            DebugLog($"✅ RemovalDetector inicializado para nodo {logicalNode.nodeValue}");
        }
        
        // Inicializar el estado del flag de deteccion
        wasRemovalDetectionEnabled = enableRemovalDetection;
        
        // FASE 3 - TAREA 3.2: Habilitar agarre si el sistema de eliminacion esta activo
        if (enableRemovalDetection && logicalNode != null && logicalNode.isPlaced && nodeVisual != null)
        {
            nodeVisual.EnableGrabbing();
            DebugLog($"🔓 Agarre habilitado para nodo {logicalNode.nodeValue} (sistema de eliminacion activo)");
        }
    }
    
    // ============================================================
    // DETECCION DE ESTADO
    // ============================================================
    
    void Update()
    {
        // NUEVO: Detectar cuando se activa enableRemovalDetection durante runtime
        if (enableRemovalDetection && !wasRemovalDetectionEnabled)
        {
            // Se acaba de activar el sistema
            wasRemovalDetectionEnabled = true;
            
            if (logicalNode != null && logicalNode.isPlaced && nodeVisual != null)
            {
                nodeVisual.EnableGrabbing();
                DebugLog($"🔓 Agarre habilitado para nodo {logicalNode.nodeValue} (sistema de eliminacion activado en runtime)");
            }
        }
        else if (!enableRemovalDetection && wasRemovalDetectionEnabled)
        {
            // Se desactivo el sistema
            wasRemovalDetectionEnabled = false;
            
            if (nodeVisual != null)
            {
                nodeVisual.DisableGrabbing();
                DebugLog($"🔒 Agarre deshabilitado para nodo {logicalNode.nodeValue} (sistema de eliminacion desactivado)");
            }
        }
        
        // Solo funcionar si el sistema esta activo
        if (!enableRemovalDetection || logicalNode == null || !logicalNode.isPlaced)
        {
            return;
        }
        
        // Detectar cambios en el estado de agarre usando polling
        bool currentlyGrabbed = distanceGrabbable != null && distanceGrabbable.isGrabbed;
        
        // DEBUG: Log cada 60 frames (1 segundo aprox) para ver el estado
        if (Time.frameCount % 60 == 0 && enableDebugLogs)
        {
            Debug.Log($"[NodeRemovalDetector] 🔍 DEBUG Estado nodo {logicalNode.nodeValue}: " +
                     $"isGrabbed={currentlyGrabbed}, " +
                     $"distanceGrabbable={distanceGrabbable != null}, " +
                     $"distanceGrabbable.isGrabbed={distanceGrabbable?.isGrabbed}");
        }
        
        // Transicion: No agarrado → Agarrado
        if (currentlyGrabbed && !isGrabbed)
        {
            isGrabbed = true;
            OnNodeGrabbed();
        }
        // Transicion: Agarrado → No agarrado
        else if (!currentlyGrabbed && isGrabbed)
        {
            isGrabbed = false;
            OnNodeReleased();
        }
        
        // Si esta agarrado, verificar distancia continuamente
        if (isGrabbed)
        {
            CheckRemovalDistance();
        }
    }
    
    // ============================================================
    // EVENTOS DE AGARRE
    // ============================================================
    
    // Se ejecuta cuando el nodo es agarrado
    private void OnNodeGrabbed()
    {
        DebugLog($"✋ Nodo {logicalNode.nodeValue} agarrado");
        
        // Descongelar Rigidbody para permitir movimiento
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;  // Permitir fisica
            rb.useGravity = false;    // Sin gravedad
            rb.constraints = RigidbodyConstraints.None;  // Sin restricciones
            DebugLog($"   🔓 Rigidbody descongelado para movimiento");
        }
        
        timeInRemovalZone = 0f;
        isInRemovalZone = false;
        removalTriggered = false;
    }
    
    /// <summary>
    /// Metodo PUBLICO que BSTNodeVisual puede llamar cuando el nodo se suelta.
    /// Este metodo se ejecuta desde el evento OnReleaseBegin() de DistanceGrabbable.
    /// </summary>
    public void NotifyNodeReleased()
    {
        // Solo ejecutar si esta agarrado actualmente
        if (!isGrabbed)
        {
            return;
        }
        
        isGrabbed = false;
        OnNodeReleased();
    }
    
    // Se ejecuta cuando el nodo es soltado
    private void OnNodeReleased()
    {
        DebugLog($"🖐️ Nodo {logicalNode.nodeValue} soltado");
        
        // Recongelar Rigidbody
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;    // Kinematic
            rb.useGravity = false;    // Sin gravedad
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            DebugLog($"   🔒 Rigidbody recongelado");
        }
        
        // Si estaba en zona de eliminacion, procesar eliminacion
        if (isInRemovalZone && !removalTriggered)
        {
            TriggerNodeRemoval();
        }
        else
        {
            // Restaurar visual normal
            RestoreNormalVisual();
        }
    }
    
    // ============================================================
    // DETECCION DE DISTANCIA
    // ============================================================
    
    // Verifica la distancia del nodo a su posicion original
    private void CheckRemovalDistance()
    {
        // Calcular distancia actual
        float currentDistance = Vector3.Distance(transform.position, originalPosition);
        
        // Verificar si esta en zona de eliminacion
        bool wasInZone = isInRemovalZone;
        isInRemovalZone = (currentDistance > removalDistanceThreshold);
        
        // Si entro a zona de eliminacion
        if (isInRemovalZone && !wasInZone)
        {
            OnEnterRemovalZone();
        }
        
        // Si salio de zona de eliminacion
        if (!isInRemovalZone && wasInZone)
        {
            OnExitRemovalZone();
        }
        
        // Si esta en zona, acumular tiempo
        if (isInRemovalZone)
        {
            timeInRemovalZone += Time.deltaTime;
            
            // Verificar si se cumplio el tiempo de espera
            if (timeInRemovalZone >= removalDelayTime && !removalTriggered)
            {
                DebugLog($"⏱️ Tiempo de espera cumplido ({timeInRemovalZone:F2}s). Listo para eliminar.");
                // ⏳ Esperamos a que el usuario SUELTE el nodo (OnNodeReleased)
                // La eliminacion se ejecutara cuando el usuario deje de presionar el grip
            }
        }
    }
    
    // Se ejecuta cuando el nodo entra en zona de eliminacion
    private void OnEnterRemovalZone()
    {
        DebugLog($"⚠️ Nodo {logicalNode.nodeValue} entro en ZONA DE ELIMINACION (>{removalDistanceThreshold}m)");
        timeInRemovalZone = 0f;
        
        // Mostrar feedback visual
        if (showRemovalIndicator)
        {
            ShowRemovalWarning();
        }
    }
    
    // Se ejecuta cuando el nodo sale de zona de eliminacion
    private void OnExitRemovalZone()
    {
        DebugLog($"✅ Nodo {logicalNode.nodeValue} salio de zona de eliminacion");
        timeInRemovalZone = 0f;
        
        // Restaurar visual normal
        RestoreNormalVisual();
    }
    
    // ============================================================
    // EJECUCION DE ELIMINACION
    // ============================================================
    
    // Activa el proceso de eliminacion del nodo
    private void TriggerNodeRemoval()
    {
        if (removalTriggered)
        {
            return; // Ya se proceso
        }
        
        removalTriggered = true;
        
        DebugLog($"🗑️ ACTIVANDO ELIMINACION de nodo {logicalNode.nodeValue}");
        
        // Verificar que tengamos TreeManager
        if (treeManager == null)
        {
            Debug.LogError("❌ No se puede eliminar: TreeManager no encontrado");
            return;
        }
        
        // Llamar al metodo de eliminacion del TreeManager
        // NOTA: Este metodo se creara en BSTTreeManager.cs
        treeManager.DeleteNodeVisual(logicalNode);
        
        // El GameObject sera destruido por el TreeManager, pero por si acaso:
        // Destroy(gameObject);
    }
    
    // ============================================================
    // FEEDBACK VISUAL
    // ============================================================
    
    // Muestra advertencia visual de eliminacion
    private void ShowRemovalWarning()
    {
        if (nodeRenderer != null && nodeRenderer.material != null)
        {
            nodeRenderer.material.color = removalWarningColor;
            DebugLog($"🎨 Cambiando color a NARANJA (advertencia de eliminacion)");
        }
    }
    
    // Restaura el visual normal del nodo
    private void RestoreNormalVisual()
    {
        if (nodeRenderer != null && originalMaterial != null)
        {
            nodeRenderer.material = originalMaterial;
            DebugLog($"🎨 Restaurando color original");
        }
    }
    
    // ============================================================
    // DEBUG
    // ============================================================
    
    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[NodeRemovalDetector] {message}");
        }
    }
    
    // Dibuja gizmos en el editor
    void OnDrawGizmosSelected()
    {
        if (logicalNode != null && logicalNode.isPlaced)
        {
            // Dibujar esfera de radio de eliminacion
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f); // Naranja transparente
            Gizmos.DrawWireSphere(originalPosition, removalDistanceThreshold);
            
            // Dibujar linea de distancia actual (si esta agarrado)
            if (isGrabbed)
            {
                Gizmos.color = isInRemovalZone ? Color.red : Color.green;
                Gizmos.DrawLine(originalPosition, transform.position);
            }
        }
    }
}
