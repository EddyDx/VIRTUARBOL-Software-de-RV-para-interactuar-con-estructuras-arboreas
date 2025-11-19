using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro; // TextMeshPro para mostrar números
using OculusSampleFramework; // Namespace de DistanceGrabbable

/// <summary>
/// FASE 3: Componente visual e interactivo para nodos del árbol BST.
/// 
/// RESPONSABILIDADES:
/// 1. Heredar de DistanceGrabbable (permite agarrar en VR)
/// 2. Mostrar el valor numérico del nodo con TextMeshPro
/// 3. Cambiar color según estado (default/correcto/incorrecto)
/// 4. Detectar cuando el jugador suelta el nodo
/// 5. Comunicarse con PlacementZone para validación
/// 
/// PARA PRINCIPIANTES:
/// - Este script convierte un objeto 3D en un nodo BST agarrable
/// - Hereda de DistanceGrabbable (sistema del Meta XR SDK)
/// - Se instanciará desde un prefab por BSTTreeManager
/// </summary>
public class BSTNodeVisual : DistanceGrabbable
{
    // ============================================================
    // REFERENCIAS A COMPONENTES (asignar en Inspector o por código)
    // ============================================================
    
    [Header("Referencias de Componentes")]
    [Tooltip("Referencia al nodo lógico BSTNode asociado")]
    public BSTNode logicNode;

    [Tooltip("TextMeshPro para mostrar el número del nodo")]
    public TextMeshPro numberText;

    [Tooltip("Renderer de la esfera (para cambiar material)")]
    public Renderer sphereRenderer;

    [Header("Feedback Visual y Auditivo (FASE 6)")]
    [Tooltip("Sistema de partículas para éxito (verde, 2 segundos)")]
    public ParticleSystem successParticles;

    [Tooltip("AudioSource para reproducir sonidos de feedback")]
    public AudioSource audioSource;

    [Tooltip("Clip de audio para colocación correcta (opcional)")]
    public AudioClip successSound;

    [Tooltip("Clip de audio para colocación incorrecta (opcional)")]
    public AudioClip errorSound;

    [Header("UI de Error (FASE 4)")]
    [Tooltip("Canvas con el mensaje de error (WorldSpace)")]
    public GameObject errorCanvas;

    [Tooltip("Duración que se muestra el texto de error (segundos)")]
    [Range(1f, 5f)]
    public float errorTextDuration = 3f;

    // ============================================================
    // CONFIGURACIÓN VISUAL
    // ============================================================
    
    [Header("Configuración Visual")]
    [Tooltip("Tamaño del texto del número")]
    public float textSize = 0.5f;

    [Tooltip("Distancia del texto desde el centro de la esfera")]
    public float textOffset = 0.6f;

    [Header("Configuración de Color (FASE 1)")]
    [Tooltip("Nombre de la propiedad del shader para cambiar color. Debe ser '_Color' para shader Standard.")]
    public string materialColorField = "_Color";

    // ============================================================
    // ESTADO INTERNO
    // ============================================================
    
    /// <summary>
    /// ¿Este nodo ya fue colocado correctamente?
    /// </summary>
    private bool isPlacedCorrectly = false;

    /// <summary>
    /// PlacementZone donde debe colocarse este nodo (se asigna al detectar)
    /// </summary>
    private PlacementZone targetZone;

    /// <summary>
    /// ¿Estamos en el proceso de feedback de colocación?
    /// </summary>
    private bool isProcessingPlacement = false;

    /// <summary>
    /// FASE 1: Color azul personalizado para spawn (muy brillante para VR)
    /// </summary>
    private Color customBlueColor = new Color(0.4f, 0.7f, 1f, 1f); // Azul cielo brillante

    /// <summary>
    /// FASE 1: Color cyan para cuando el nodo está agarrado/apuntado
    /// </summary>
    private Color customCyanColor = new Color(0f, 1f, 1f, 1f); // Cyan brillante

    /// <summary>
    /// FASE 1: Material verde personalizado para nodo colocado
    /// </summary>
    private Color customGreenColor = new Color(0f, 1f, 0f, 1f); // Verde brillante

    /// <summary>
    /// FASE 1: Material único para este nodo (copia independiente)
    /// CRÍTICO: Cada nodo necesita su propia copia de material para evitar
    /// que el SDK sobrescriba los colores
    /// </summary>
    private Material nodeMaterial;

    // ============================================================
    // CONFIGURACIÓN DE FEEDBACK DE ERROR (FASE 2)
    // ============================================================

    [Header("Configuración de Error (FASE 2)")]
    [Tooltip("Duración de la pulsación roja al cometer error (segundos)")]
    [Range(1f, 5f)]
    public float errorPulseDuration = 3f;

    [Tooltip("Duración del retorno suave al spawn (segundos)")]
    [Range(0.5f, 3f)]
    public float returnToSpawnDuration = 1f;

    [Tooltip("Escala máxima durante la pulsación de error (1.0 = normal)")]
    [Range(1.0f, 1.5f)]
    public float errorPulseMaxScale = 1.2f;

    /// <summary>
    /// Color rojo para feedback de error
    /// </summary>
    private Color errorRedColor = new Color(1f, 0f, 0f, 1f); // Rojo brillante

    /// <summary>
    /// Posición del spawn guardada para retorno
    /// </summary>
    private Vector3 spawnPosition;

    /// <summary>
    /// Escala original del nodo
    /// </summary>
    private Vector3 originalScale;

    /// <summary>
    /// FASE 3 - TAREA 3.2: Tracking del estado de agarre del frame anterior.
    /// Usado para detectar la transición de agarrado → soltado.
    /// </summary>
    private bool wasGrabbedLastFrame = false;

    // ============================================================
    // DEBUG
    // ============================================================
    
    [Header("Debug")]
    [Tooltip("Mostrar logs de debug")]
    public bool enableDebugLogs = true;

    // ============================================================
    // OVERRIDE: Prevenir NullReferenceException del SDK
    // ============================================================
    
    /// <summary>
    /// BUGFIX: Override del setter InRange para prevenir NullReferenceException
    /// en DistanceGrabbable.RefreshCrosshair() del SDK de Meta.
    /// El SDK intenta acceder a un crosshair que no existe en nuestro setup.
    /// </summary>
    public new bool InRange
    {
        get => base.InRange;
        set
        {
            // Guardar el valor en la clase base sin llamar a RefreshCrosshair del SDK
            if (base.InRange != value)
            {
                base.InRange = value;
                // Llamar a nuestro propio RefreshCrosshair (seguro)
                if (nodeMaterial != null)
                {
                    RefreshCrosshair();
                }
            }
        }
    }

    // ============================================================
    // INICIALIZACIÓN
    // ============================================================

    /// <summary>
    /// Start se ejecuta al iniciar el objeto.
    /// NOTA: Usamos override porque DistanceGrabbable tiene su propio Start.
    /// FASE 4: Manejamos el caso cuando no hay GrabManager en la escena (antes de VR).
    /// </summary>
    protected override void Start()
    {
        // IMPORTANTE: Llamar al Start del padre (DistanceGrabbable)
        // NOTA: Esto puede generar un warning si no hay GrabManager, pero no es crítico
        try
        {
            base.Start();
        }
        catch (System.Exception e)
        {
            // Si falla (por falta de GrabManager), solo advertimos
            if (enableDebugLogs)
            {
                Debug.LogWarning($"[BSTNodeVisual] DistanceGrabbable.Start() falló (esperado sin VR setup): {e.Message}");
            }
        }

        // Validar componentes
        ValidateComponents();

        // FASE 1: Crear material único para este nodo
        CreateUniqueMaterial();

        // ELIMINADO: ApplyDefaultMaterial() sobrescribía el material único
        // ApplyDefaultMaterial();

        // FASE 1: Aplicar color azul inicial
        RefreshCrosshair();

        DebugLog($"✅ BSTNodeVisual inicializado - Valor: {(logicNode != null ? logicNode.nodeValue.ToString() : "Sin nodo")}");
    }

    /// <summary>
    /// FASE 1: Update para mantener el color actualizado constantemente.
    /// Fuerza actualización cada frame para evitar que el SDK sobrescriba nuestros colores.
    /// FASE 3: Detecta cuando el nodo se suelta para notificar a NodeRemovalDetector.
    /// </summary>
    private void Update()
    {
        // Forzar actualización de color para mantener estado correcto
        // (el SDK puede intentar sobrescribir nuestros colores)
        if (Time.frameCount % 5 == 0) // Solo cada 5 frames para optimizar
        {
            RefreshCrosshair();
        }
        
        // FASE 3 - TAREA 3.2: Detectar cuando el nodo se suelta
        // Polling para detectar cambio de isGrabbed=True a isGrabbed=False
        bool currentlyGrabbed = this.isGrabbed;  // DistanceGrabbable.isGrabbed
        
        // Si cambió de agarrado a soltado, notificar a NodeRemovalDetector
        if (wasGrabbedLastFrame && !currentlyGrabbed)
        {
            DebugLog($"👋 Nodo {(logicNode != null ? logicNode.nodeValue.ToString() : "?")} SOLTADO");
            
            // Notificar al NodeRemovalDetector si existe
            NodeRemovalDetector removalDetector = GetComponent<NodeRemovalDetector>();
            if (removalDetector != null && removalDetector.enableRemovalDetection)
            {
                removalDetector.NotifyNodeReleased();
            }
        }
        else if (!wasGrabbedLastFrame && currentlyGrabbed)
        {
            DebugLog($"🤚 Nodo {(logicNode != null ? logicNode.nodeValue.ToString() : "?")} AGARRADO");
        }
        
        wasGrabbedLastFrame = currentlyGrabbed;
    }

    // ============================================================
    // SOBRESCRITURA DE SISTEMA DE COLORES (FASE 1)
    // ============================================================

    /// <summary>
    /// FASE 1: Crea un material único para este nodo.
    /// CRÍTICO: Esto evita que todos los nodos compartan el mismo material
    /// y permite cambiar colores independientemente.
    /// </summary>
    private void CreateUniqueMaterial()
    {
        if (sphereRenderer == null)
        {
            DebugLog("⚠️ CreateUniqueMaterial: No hay Renderer");
            return;
        }

        // Crear copia única del material
        nodeMaterial = new Material(sphereRenderer.sharedMaterial);
        nodeMaterial.name = $"NodeMaterial_{gameObject.name}";
        
        // CRÍTICO: Aplicar color azul INMEDIATAMENTE al crear el material
        if (!string.IsNullOrEmpty(materialColorField))
        {
            nodeMaterial.SetColor(materialColorField, customBlueColor);
            DebugLog($"✅ Material único creado con color AZUL: {nodeMaterial.name}");
        }
        else
        {
            DebugLog($"⚠️ Material único creado pero materialColorField vacío: {nodeMaterial.name}");
        }
        
        // Asignar el material al renderer
        sphereRenderer.material = nodeMaterial;
    }

    /// <summary>
    /// FASE 1: Sobrescribe el sistema de colores de DistanceGrabbable.
    /// 
    /// REGLAS DE COLOR SIMPLIFICADAS:
    /// - Spawn por defecto: AZUL BRILLANTE
    /// - Apuntado/Agarrado: CYAN BRILLANTE
    /// - Colocado correctamente: VERDE (permanente, nunca cambia)
    /// - Lejos del spawn (no colocado): NEGRO
    /// 
    /// PARA PRINCIPIANTES:
    /// - Este método se llama manualmente desde Update(), GrabBegin(), GrabEnd(), etc.
    /// - Aplica colores DIRECTAMENTE al material (no MaterialPropertyBlock)
    /// </summary>
    private void RefreshCrosshair()
    {
        if (nodeMaterial == null || string.IsNullOrEmpty(materialColorField))
        {
            DebugLog("⚠️ RefreshCrosshair: nodeMaterial o materialColorField no configurado");
            return;
        }

        // ===== CASO 1: NODO COLOCADO = VERDE PERMANENTE =====
        if (isPlacedCorrectly)
        {
            nodeMaterial.SetColor(materialColorField, customGreenColor);
            DebugLog($"🎨 RefreshCrosshair: Nodo colocado → VERDE permanente");
            return;
        }

        // ===== CASO 2: AGARRADO O APUNTADO = CYAN =====
        if (isGrabbed || Targeted)
        {
            nodeMaterial.SetColor(materialColorField, customCyanColor);
            string estado = isGrabbed ? "AGARRADO" : "APUNTADO";
            DebugLog($"🎨 RefreshCrosshair: {estado} → CYAN brillante");
            return;
        }

        // ===== CASO 3: EN RANGO (spawn) = AZUL =====
        if (InRange)
        {
            nodeMaterial.SetColor(materialColorField, customBlueColor);
            DebugLog($"🎨 RefreshCrosshair: En rango spawn → AZUL brillante");
            return;
        }

        // ===== CASO 4: LEJOS DEL SPAWN = NEGRO =====
        nodeMaterial.SetColor(materialColorField, Color.black);
        DebugLog($"🎨 RefreshCrosshair: Lejos del spawn → NEGRO");
    }

    /// <summary>
    /// Valida que todos los componentes necesarios estén presentes.
    /// </summary>
    private void ValidateComponents()
    {
        // Buscar componentes si no están asignados
        if (numberText == null)
        {
            numberText = GetComponentInChildren<TextMeshPro>();
            if (numberText == null)
            {
                Debug.LogWarning($"⚠️ {gameObject.name}: No se encontró TextMeshPro. El número no se mostrará.");
            }
        }

        if (sphereRenderer == null)
        {
            sphereRenderer = GetComponent<Renderer>();
            if (sphereRenderer == null)
            {
                Debug.LogError($"❌ {gameObject.name}: No se encontró Renderer. No se podrán cambiar colores.");
            }
        }
    }

    // ============================================================
    // INICIALIZACIÓN PÚBLICA (llamado por BSTTreeManager)
    // ============================================================

    /// <summary>
    /// Inicializa el nodo visual con su nodo lógico asociado.
    /// Este método será llamado por BSTTreeManager al crear el prefab.
    /// </summary>
    /// <param name="node">Nodo lógico BSTNode</param>
    public void Initialize(BSTNode node)
    {
        DebugLog($"🔧 Inicializando BSTNodeVisual con nodo lógico: {node?.nodeValue}");

        logicNode = node;

        // FASE 2: Guardar posición de spawn y escala original
        spawnPosition = transform.position;
        originalScale = transform.localScale;
        DebugLog($"📍 Spawn guardado: {spawnPosition}, Escala: {originalScale}");

        // FASE 7: Registrar el Transform visual en el nodo lógico para LineRenderers
        if (logicNode != null)
        {
            logicNode.visualTransform = this.transform;
        }

        // Actualizar el texto con el valor del nodo
        if (numberText != null && logicNode != null)
        {
            numberText.text = logicNode.nodeValue.ToString();
            //numberText.fontSize = textSize;
            
            // Posicionar el texto mirando hacia adelante
            //numberText.transform.localPosition = new Vector3(0, 0, textOffset);
            //numberText.alignment = TextAlignmentOptions.Center;
            
            DebugLog($"✅ Texto actualizado: {logicNode.nodeValue}");
        }

        // FASE 1: Aplicar color azul inicial al spawnearse
        RefreshCrosshair();

        // Nombrar el GameObject para fácil identificación
        gameObject.name = $"BSTNodeVisual_{node.nodeValue}";
    }

    // ============================================================
    // GESTIÓN DE MATERIALES Y COLORES
    // ============================================================

    /// <summary>
    /// Aplica el material por defecto del nodo.
    /// </summary>
    private void ApplyDefaultMaterial()
    {
        if (BSTMaterialManager.Instance != null && sphereRenderer != null)
        {
            Material defaultMat = BSTMaterialManager.Instance.GetDefaultNodeMaterial();
            if (defaultMat != null)
            {
                sphereRenderer.material = defaultMat;
                DebugLog("✅ Material por defecto aplicado");
            }
        }
    }

    /// <summary>
    /// Cambia el material a "correcto" (verde).
    /// Se llama cuando el nodo se coloca correctamente.
    /// </summary>
    public void ApplyCorrectMaterial()
    {
        if (BSTMaterialManager.Instance != null && sphereRenderer != null)
        {
            Material correctMat = BSTMaterialManager.Instance.GetCorrectNodeMaterial();
            if (correctMat != null)
            {
                sphereRenderer.material = correctMat;
                DebugLog("✅ Material CORRECTO aplicado (verde)");
            }
        }
    }

    /// <summary>
    /// Cambia el material a "incorrecto" (rojo) temporalmente.
    /// Se llama cuando el nodo se coloca en posición incorrecta.
    /// </summary>
    public void ApplyIncorrectMaterial()
    {
        if (BSTMaterialManager.Instance != null && sphereRenderer != null)
        {
            Material incorrectMat = BSTMaterialManager.Instance.GetIncorrectNodeMaterial();
            if (incorrectMat != null)
            {
                sphereRenderer.material = incorrectMat;
                DebugLog("❌ Material INCORRECTO aplicado (rojo)");
            }
        }
    }

    // ============================================================
    // EVENTOS DE GRABBING (heredados de OVRGrabbable)
    // ============================================================

    /// <summary>
    /// FASE 1: Se ejecuta cuando el jugador AGARRA el nodo.
    /// Actualiza el color a AZUL inmediatamente.
    /// </summary>
    public override void GrabBegin(OVRGrabber hand, Collider grabPoint)
    {
        base.GrabBegin(hand, grabPoint);
        
        DebugLog($"🤚 Nodo {logicNode?.nodeValue} AGARRADO");
        
        // Forzar actualización de color a AZUL
        RefreshCrosshair();
    }

    /// <summary>
    /// Se ejecuta cuando el jugador SUELTA el nodo.
    /// PARA PRINCIPIANTES: 
    /// - OVRGrabbable detecta automáticamente cuando sueltas el objeto
    /// - Aquí validamos si el nodo está en una posición correcta
    /// </summary>
    public override void GrabEnd(Vector3 linearVelocity, Vector3 angularVelocity)
    {
        // Llamar al método del padre
        base.GrabEnd(linearVelocity, angularVelocity);

        DebugLog($"👋 Nodo {logicNode?.nodeValue} SOLTADO");
        
        // Actualizar color según nueva posición
        RefreshCrosshair();

        // Si ya está colocado, no hacer nada
        if (isPlacedCorrectly)
        {
            DebugLog("Nodo ya colocado correctamente, ignorando suelta");
            return;
        }

        DebugLog($"🎯 Nodo {logicNode?.nodeValue} soltado en posición {transform.position}");

        // Validar posición (se implementará en Fase 5)
        // Por ahora solo logueamos el evento
        CheckPlacementPosition();
    }

    // ============================================================
    // VALIDACIÓN DE POSICIÓN (FASE 4-5)
    // ============================================================

    /// <summary>
    /// Verifica si el nodo fue soltado en una posición válida.
    /// FASE 4-5: Implementa la validación completa y notifica al BSTTreeManager.
    /// </summary>
    private void CheckPlacementPosition()
    {
        if (isProcessingPlacement)
        {
            DebugLog("⚠️ Ya estamos procesando una colocación");
            return;
        }

        if (logicNode == null)
        {
            Debug.LogError("❌ logicNode es null, no se puede validar posición");
            return;
        }

        DebugLog($"🔍 Buscando PlacementZone cercana para nodo {logicNode.nodeValue}...");

        // Buscar PlacementZones cercanas
        Collider[] nearbyColliders = Physics.OverlapSphere(transform.position, 0.5f);
        
        PlacementZone closestZone = null;
        float closestDistance = float.MaxValue;

        foreach (Collider col in nearbyColliders)
        {
            PlacementZone zone = col.GetComponent<PlacementZone>();
            
            if (zone != null && !zone.IsOccupied())
            {
                float distance = Vector3.Distance(transform.position, zone.transform.position);
                
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestZone = zone;
                }
            }
        }

        // Verificar si encontramos una zona
        if (closestZone == null)
        {
            // MEJORA: Si no hay PlacementZone cercana, simplemente dejar el nodo donde está
            // NO activar feedback de error (solo se activa si el nodo está dentro de una zona incorrecta)
            DebugLog("ℹ️ No hay PlacementZone cercana - nodo soltado fuera de zona. Permanece en posición actual.");
            return;
        }

        targetZone = closestZone;
        DebugLog($"📍 PlacementZone más cercana: nodo {targetZone.GetAssociatedNode()?.nodeValue}");

        // VALIDACIÓN: ¿Es la zona correcta para este nodo?
        bool isCorrectZone = targetZone.ValidateNode(logicNode.nodeValue);

        if (isCorrectZone)
        {
            DebugLog($"✅ ¡CORRECTO! Nodo {logicNode.nodeValue} en la posición correcta");
            HandleCorrectPlacement();
        }
        else
        {
            // MEJORA: Solo activar feedback de error si el nodo está DENTRO de una PlacementZone incorrecta
            DebugLog($"❌ INCORRECTO: Nodo {logicNode.nodeValue} colocado en zona del nodo {targetZone.GetAssociatedNode()?.nodeValue}");
            HandleIncorrectPlacement();
        }
    }

    /// <summary>
    /// Maneja la colocación correcta del nodo.
    /// FASE 4: Notifica al BSTTreeManager y marca la zona como ocupada.
    /// MEJORA 2: Resetea la rotación a (0, 0, 0).
    /// </summary>
    private void HandleCorrectPlacement()
    {
        isProcessingPlacement = true;

        // Posicionar exactamente en la zona (snap)
        transform.position = targetZone.transform.position;

        // Aplicar rotación del nodo desde BSTTreeManager (si está configurado)
        if (BSTTreeManager.Instance != null)
        {
            transform.rotation = Quaternion.Euler(0f, BSTTreeManager.Instance.nodeRotationY, 0f);
        }
        else
        {
            transform.rotation = Quaternion.identity;
        }

        // Marcar este nodo como colocado
        MarkAsPlacedCorrectly();

        // Marcar la zona como ocupada
        targetZone.MarkAsOccupied();

        // Notificar al BSTTreeManager
        if (BSTTreeManager.Instance != null)
        {
            BSTTreeManager.Instance.OnNodePlacedCorrectly(logicNode);
        }
        else
        {
            Debug.LogWarning("⚠️ BSTTreeManager.Instance es null");
        }
    }

    /// <summary>
    /// Maneja la colocación incorrecta del nodo.
    /// FASE 2+3 MEJORADA: Inicia secuencia de error (pulsación + retorno + destrucción).
    /// NO notifica al BSTTreeManager hasta el final para evitar spawn duplicado.
    /// </summary>
    private void HandleIncorrectPlacement()
    {
        if (isProcessingPlacement) return;

        isProcessingPlacement = true;
        DebugLog($"❌ Colocación INCORRECTA detectada para nodo {logicNode?.nodeValue}");

        // FASE 2+3 MEJORADA: NO notificar al BSTTreeManager todavía
        // La notificación se hará AL FINAL de ErrorFeedbackSequence() antes de destruir

        // Iniciar secuencia de error mejorada
        StartCoroutine(ErrorFeedbackSequence());
    }

    /// <summary>
    /// Marca este nodo como correctamente colocado.
    /// FASE 1 MEJORADA: Bloqueo INMEDIATO + feedback visual.
    /// </summary>
    public void MarkAsPlacedCorrectly()
    {
        // Marcar inmediatamente para evitar múltiples validaciones
        isPlacedCorrectly = true;
        
        // Marcar el nodo lógico también
        if (logicNode != null)
        {
            logicNode.MarkAsPlaced();
        }

        // FASE 1 MEJORADA: BLOQUEO INMEDIATO (antes de feedback visual)
        DebugLog($"🔒 BLOQUEANDO nodo {logicNode?.nodeValue} INMEDIATAMENTE...");
        LockNodePermanently();

        DebugLog($"✅ Nodo {logicNode?.nodeValue} BLOQUEADO, iniciando feedback visual...");

        // FASE 6: Iniciar coroutine para feedback visual (2 segundos)
        // NOTA: El nodo ya está bloqueado, solo mostramos feedback
        StartCoroutine(ShowTemporarySuccessFeedback());
    }

    /// <summary>
    /// FASE 1 MEJORADA: Muestra feedback visual de éxito (nodo YA está bloqueado).
    /// 1. Aplica material verde
    /// 2. Activa partículas verdes
    /// 3. Reproduce sonido de éxito (opcional)
    /// 4. Espera 2 segundos
    /// 
    /// NOTA: El nodo ya fue bloqueado en MarkAsPlacedCorrectly(), este método solo muestra feedback.
    /// </summary>
    private IEnumerator ShowTemporarySuccessFeedback()
    {
        // FASE 1: Forzar color verde inmediatamente
        RefreshCrosshair();

        // Aplicar material verde temporal (ahora usa BSTMaterialManager)
        ApplyCorrectMaterial();
        DebugLog($"💚 Material verde aplicado a nodo {logicNode?.nodeValue} (permanente)");

        // Activar partículas de éxito si están asignadas
        if (successParticles != null)
        {
            successParticles.Play();
            DebugLog($"✨ Partículas de éxito activadas para nodo {logicNode?.nodeValue}");
        }
        else
        {
            DebugLog($"⚠️ BSTNodeVisual: No hay ParticleSystem asignado en el prefab");
        }

        // Reproducir sonido de éxito si está asignado
        if (audioSource != null && successSound != null)
        {
            audioSource.PlayOneShot(successSound);
            DebugLog($"🔊 Sonido de éxito reproducido para nodo {logicNode?.nodeValue}");
        }
        else if (audioSource != null && successSound == null)
        {
            DebugLog($"⚠️ BSTNodeVisual: AudioSource presente pero sin AudioClip asignado (opcional)");
        }

        // Esperar 2 segundos para que el jugador vea el feedback
        yield return new WaitForSeconds(2f);

        DebugLog($"✅ Feedback visual completado para nodo {logicNode?.nodeValue}");
    }

    /// <summary>
    /// FASE 1: Bloquea permanentemente el nodo para que NO pueda ser agarrado nunca más.
    /// 
    /// MÉTODO DE BLOQUEO TRIPLE:
    /// 1. Desactiva el script DistanceGrabbable (this.enabled = false)
    /// 2. Cambia Layer a 0 "Default" (DistanceGrabber solo detecta Layer 8)
    /// 3. Congela completamente el Rigidbody (RigidbodyConstraints.FreezeAll)
    /// 
    /// PARA PRINCIPIANTES:
    /// - this.enabled = false → El script DistanceGrabbable deja de funcionar
    /// - Layer 0 → DistanceGrabber NO detecta este objeto (solo detecta Layer 8)
    /// - FreezeAll → El Rigidbody no se puede mover de ninguna manera
    /// 
    /// FASE 3 - NOTA: Este metodo NO se llama si NodeRemovalDetector.enableRemovalDetection esta activo.
    /// </summary>
    private void LockNodePermanently()
    {
        // FASE 3 - TAREA 3.2: Verificar si el sistema de eliminacion esta activo
        NodeRemovalDetector removalDetector = GetComponent<NodeRemovalDetector>();
        if (removalDetector != null && removalDetector.enableRemovalDetection)
        {
            // Si el sistema de eliminacion esta activo, NO bloquear el nodo
            DebugLog($"🔓 Nodo {logicNode?.nodeValue} NO bloqueado - Sistema de eliminacion activo");
            
            // Solo congelar el Rigidbody para que no caiga, pero mantener DistanceGrabbable activo
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                DebugLog($"   🔒 Rigidbody congelado (pero agarre sigue activo)");
            }
            return;
        }

        // BLOQUEO 1: Desactivar DistanceGrabbable completamente
        this.enabled = false;
        DebugLog($"   🔒 DistanceGrabbable desactivado (this.enabled = false)");

        // BLOQUEO 2: Cambiar Layer a "Default" (0)
        // DistanceGrabber solo detecta objetos en Layer 8 "Grabbable"
        gameObject.layer = LayerMask.NameToLayer("Default");
        DebugLog($"   🔒 Layer cambiado a 0 (Default) - NO detectable por DistanceGrabber");

        // BLOQUEO 3: Congelar COMPLETAMENTE el Rigidbody
        Rigidbody rb2 = GetComponent<Rigidbody>();
        if (rb2 != null)
        {
            rb2.isKinematic = true;
            rb2.useGravity = false;
            rb2.constraints = RigidbodyConstraints.FreezeAll;  // ✅ CONGELAR TODO
            rb2.velocity = Vector3.zero;
            rb2.angularVelocity = Vector3.zero;
            
            DebugLog($"   🔒 Rigidbody congelado completamente (FreezeAll)");
        }
        else
        {
            Debug.LogWarning($"⚠️ Nodo {logicNode?.nodeValue} no tiene Rigidbody - no se puede congelar física");
        }

        DebugLog($"✅ Nodo {logicNode?.nodeValue} BLOQUEADO con 3 métodos (Script OFF + Layer 0 + Freeze)");
    }

    /// <summary>
    /// FASE 3 - TAREA 3.2: Habilita el agarre de un nodo ya colocado (para eliminacion).
    /// Revierte el bloqueo de LockNodePermanently().
    /// </summary>
    public void EnableGrabbing()
    {
        DebugLog($"🔓 Habilitando agarre para nodo {logicNode?.nodeValue}");

        // Reactivar DistanceGrabbable
        this.enabled = true;
        DebugLog($"   ✅ DistanceGrabbable reactivado (this.enabled = true)");

        // Restaurar Layer 8 "Grabbable"
        gameObject.layer = LayerMask.NameToLayer("Grabbable");
        DebugLog($"   ✅ Layer cambiado a 8 (Grabbable) - Detectable por DistanceGrabber");

        // Descongelar Rigidbody (pero mantener kinematic para que no caiga)
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;  // Mantener kinematic
            rb.useGravity = false;   // Sin gravedad
            rb.constraints = RigidbodyConstraints.None;  // Descongelar restricciones
            
            DebugLog($"   ✅ Rigidbody descongelado (pero kinematic activo)");
        }

        DebugLog($"✅ Nodo {logicNode?.nodeValue} DESBLOQUEADO y listo para agarrar");
    }

    /// <summary>
    /// FASE 3 - TAREA 3.2: Deshabilita el agarre de un nodo (reversa de EnableGrabbing).
    /// </summary>
    public void DisableGrabbing()
    {
        LockNodePermanently();
    }

    // ============================================================
    // SISTEMA DE ERROR MEJORADO (FASE 2 + 3)
    // ============================================================

    /// <summary>
    /// FASE 2: Secuencia de feedback de error mejorada.
    /// Pulsación roja 3s + vibración háptica + retorno suave al spawn.
    /// </summary>
    private IEnumerator ErrorFeedbackSequence()
    {
        DebugLog($"❌ INICIANDO secuencia de error para nodo {logicNode?.nodeValue}");

        // PASO 1: Bloquear temporalmente el script para evitar agarre
        this.enabled = false;
        DebugLog($"   🔒 Script desactivado temporalmente");

        // PASO 2: Reproducir sonido de error (si está asignado)
        if (audioSource != null && errorSound != null)
        {
            audioSource.PlayOneShot(errorSound);
            DebugLog($"   🔊 Sonido de error reproducido");
        }

        // PASO 3: FASE 3 - VIBRACIÓN HÁPTICA (ambos controladores, 0.2s)
        OVRInput.SetControllerVibration(0.5f, 0.5f, OVRInput.Controller.LTouch);
        OVRInput.SetControllerVibration(0.5f, 0.5f, OVRInput.Controller.RTouch);
        DebugLog($"   📳 Vibración háptica activada (0.2s)");

        // Iniciar coroutine para detener vibración después de 0.2s (no bloquea la pulsación)
        StartCoroutine(StopVibrationAfterDelay(0.2f));

        // PASO 3.5: FASE 4 - MOSTRAR UI DE ERROR
        if (errorCanvas != null)
        {
            errorCanvas.SetActive(true);
            DebugLog($"   📝 Canvas de error mostrado");
        }

        // PASO 4: Pulsación roja durante errorPulseDuration segundos (3s)
        float elapsed = 0f;
        float pulseFrequency = 2f; // 2 pulsaciones por segundo

        while (elapsed < errorPulseDuration)
        {
            elapsed += Time.deltaTime;
            float normalizedTime = elapsed / errorPulseDuration;

            // Calcular pulsación de color (rojo ↔ rojo oscuro)
            float colorPulse = Mathf.PingPong(Time.time * pulseFrequency, 1f);
            Color currentColor = Color.Lerp(errorRedColor * 0.5f, errorRedColor, colorPulse);

            // Calcular pulsación de escala (1.0 ↔ errorPulseMaxScale)
            float scalePulse = Mathf.PingPong(Time.time * pulseFrequency, 1f);
            float currentScale = Mathf.Lerp(1f, errorPulseMaxScale, scalePulse);

            // Aplicar color y escala
            if (nodeMaterial != null && !string.IsNullOrEmpty(materialColorField))
            {
                nodeMaterial.SetColor(materialColorField, currentColor);
            }
            transform.localScale = originalScale * currentScale;

            yield return null;
        }

        // PASO 4.5: FASE 4 - OCULTAR UI DE ERROR (después de pulsación, antes de retorno)
        if (errorCanvas != null)
        {
            errorCanvas.SetActive(false);
            DebugLog($"   📝 Canvas de error ocultado (fin de pulsación)");
        }

        // PASO 5: Retorno suave a la posición de spawn (1s)
        DebugLog($"   🔄 Iniciando retorno a spawn: {spawnPosition}");
        Vector3 startPosition = transform.position;
        elapsed = 0f;

        while (elapsed < returnToSpawnDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / returnToSpawnDuration;
            
            // Lerp suave con curva ease-out
            float smoothT = 1f - Mathf.Pow(1f - t, 3f);
            transform.position = Vector3.Lerp(startPosition, spawnPosition, smoothT);

            yield return null;
        }

        // Asegurar posición final exacta
        transform.position = spawnPosition;
        DebugLog($"   ✅ Nodo retornado a spawn: {spawnPosition}");

        // PASO 6: Restaurar color azul y escala original (mantener feedback visual antes de destruir)
        transform.localScale = originalScale;
        if (nodeMaterial != null && !string.IsNullOrEmpty(materialColorField))
        {
            nodeMaterial.SetColor(materialColorField, customBlueColor);
            DebugLog($"   🎨 Color restaurado a AZUL (pre-destrucción)");
        }

        // PASO 7: DESTRUIR EL NODO (simplifica código, evita duplicados)
        DebugLog($"   💥 Destruyendo nodo {logicNode?.nodeValue} después de animación de error");
        
        // FASE 2+3 MEJORADA: Notificar al BSTTreeManager AHORA (antes de destruir)
        // Esto hará que el Manager espere 3.05s para spawnear el nuevo nodo
        if (BSTTreeManager.Instance != null && logicNode != null)
        {
            BSTTreeManager.Instance.OnNodePlacedIncorrectly(logicNode);
        }

        // Destruir este nodo
        Destroy(gameObject);
        
        DebugLog($"✅ Secuencia de error COMPLETADA - Nodo destruido");
    }

    /// <summary>
    /// FASE 3: Coroutine auxiliar para detener la vibración después de un delay.
    /// Se ejecuta en paralelo a la pulsación para no bloquear la animación.
    /// </summary>
    private IEnumerator StopVibrationAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.LTouch);
        OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.RTouch);
        DebugLog($"   📳 Vibración háptica detenida");
    }

    /// <summary>
    /// OBSOLETO - REEMPLAZADO POR ErrorFeedbackSequence()
    /// Feedback de colocación incorrecta.
    /// FASE 6: Aplica material rojo, reproduce sonido de error y destruye el nodo.
    /// </summary>
    [System.Obsolete("Usar ErrorFeedbackSequence() en su lugar", true)]
    public void MarkAsIncorrect()
    {
        if (isProcessingPlacement) return;

        isProcessingPlacement = true;

        // Aplicar material rojo
        ApplyIncorrectMaterial();

        // FASE 6: Reproducir sonido de error si está asignado
        if (audioSource != null && errorSound != null)
        {
            audioSource.PlayOneShot(errorSound);
            DebugLog($"🔊 Sonido de error reproducido para nodo {logicNode?.nodeValue}");
        }
        else if (audioSource != null && errorSound == null)
        {
            DebugLog($"⚠️ BSTNodeVisual: AudioSource presente pero sin AudioClip de error asignado (opcional)");
        }
        
        DebugLog($"❌ Nodo {logicNode?.nodeValue} colocado INCORRECTAMENTE - será destruido");

        // Destruir después de 1 segundo (para que se vea el feedback rojo)
        StartCoroutine(DestroyAfterDelay(1f));
    }

    /// <summary>
    /// Corrutina que destruye el nodo después de un delay.
    /// FASE 4: El BSTTreeManager ya fue notificado, solo destruimos el GameObject.
    /// </summary>
    /// <param name="delay">Tiempo de espera en segundos</param>
    /// <returns></returns>
    private IEnumerator DestroyAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        DebugLog($"💥 Destruyendo nodo visual {logicNode?.nodeValue}");
        
        Destroy(gameObject);
    }

    // ============================================================
    // ACCESORES PÚBLICOS
    // ============================================================

    /// <summary>
    /// Obtiene el nodo lógico asociado.
    /// </summary>
    /// <returns>BSTNode lógico</returns>
    public BSTNode GetLogicNode()
    {
        return logicNode;
    }

    /// <summary>
    /// Verifica si este nodo ya fue colocado correctamente.
    /// </summary>
    /// <returns>True si está colocado, False si no</returns>
    public bool IsPlaced()
    {
        return isPlacedCorrectly;
    }

    // ============================================================
    // DEBUG
    // ============================================================

    /// <summary>
    /// Log condicional según enableDebugLogs.
    /// </summary>
    /// <param name="message">Mensaje a imprimir</param>
    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[BSTNodeVisual] {message}");
        }
    }

    /// <summary>
    /// FASE 3 - TAREA 3.2: Actualiza el texto visual del nodo.
    /// Usado cuando se elimina un nodo con dos hijos y se copia el valor del sucesor.
    /// </summary>
    /// <param name="newValue">Nuevo valor a mostrar</param>
    public void UpdateValueDisplay(int newValue)
    {
        Debug.Log($"[BSTNodeVisual] 🔧 UpdateValueDisplay llamado con valor {newValue} en GameObject {gameObject.name}");
        
        if (numberText == null)
        {
            Debug.LogError($"[BSTNodeVisual] ❌ CRÍTICO: numberText es NULL en GameObject {gameObject.name}");
            // Intentar encontrarlo ahora
            numberText = GetComponentInChildren<TextMeshPro>();
            if (numberText == null)
            {
                Debug.LogError($"[BSTNodeVisual] ❌ No se pudo encontrar TextMeshPro en hijos de {gameObject.name}");
                return;
            }
            else
            {
                Debug.Log($"[BSTNodeVisual] ✅ TextMeshPro encontrado mediante GetComponentInChildren");
            }
        }
        
        string oldText = numberText.text;
        numberText.text = newValue.ToString();
        
        // Forzar actualización visual de TextMeshPro
        if (numberText.mesh != null)
        {
            numberText.ForceMeshUpdate();
        }
        
        Debug.Log($"[BSTNodeVisual] ✅ Texto actualizado: '{oldText}' → '{numberText.text}' (valor {newValue})");
        
        // Actualizar el nombre del GameObject para consistencia
        string oldName = gameObject.name;
        gameObject.name = $"BSTNodeVisual_{newValue}";
        Debug.Log($"[BSTNodeVisual] 🏷️ GameObject renombrado: '{oldName}' → '{gameObject.name}'");
    }

    /// <summary>
    /// Dibuja gizmos para visualizar el nodo en Scene view.
    /// </summary>
    void OnDrawGizmos()
    {
        if (logicNode != null)
        {
            // Color según estado
            if (isPlacedCorrectly)
            {
                Gizmos.color = Color.green;
            }
            else if (isGrabbed)
            {
                Gizmos.color = Color.yellow;
            }
            else
            {
                Gizmos.color = Color.cyan;
            }

            // Dibujar línea hacia la posición objetivo
            if (logicNode.targetPosition != Vector3.zero)
            {
                Gizmos.DrawLine(transform.position, logicNode.targetPosition);
            }
        }
    }
}
