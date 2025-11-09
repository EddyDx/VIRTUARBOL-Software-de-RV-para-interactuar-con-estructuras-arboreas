using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using OculusSampleFramework;

// Componente visual e interactivo para nodos BST
// Hereda de DistanceGrabbable para poder agarrarlo en VR
// Muestra el numero del nodo y cambia de color segun el estado
public class BSTNodeVisual : DistanceGrabbable
{
    [Header("Referencias de Componentes")]
    [Tooltip("Referencia al nodo logico BSTNode asociado")]
    public BSTNode logicNode;

    [Tooltip("TextMeshPro para mostrar el numero del nodo")]
    public TextMeshPro numberText;

    [Tooltip("Renderer de la esfera (para cambiar material)")]
    public Renderer sphereRenderer;

    [Header("Feedback Visual y Auditivo")]
    [Tooltip("Sistema de particulas para exito (verde, 2 segundos)")]
    public ParticleSystem successParticles;

    [Tooltip("AudioSource para reproducir sonidos de feedback")]
    public AudioSource audioSource;

    [Tooltip("Clip de audio para colocacion correcta (opcional)")]
    public AudioClip successSound;

    [Tooltip("Clip de audio para colocacion incorrecta (opcional)")]
    public AudioClip errorSound;

    [Header("UI de Error")]
    [Tooltip("Canvas con el mensaje de error (WorldSpace)")]
    public GameObject errorCanvas;

    [Tooltip("Duracion que se muestra el texto de error (segundos)")]
    [Range(1f, 5f)]
    public float errorTextDuration = 3f;

    [Header("Configuracion Visual")]
    [Tooltip("Tamaño del texto del numero")]
    public float textSize = 0.5f;

    [Tooltip("Distancia del texto desde el centro de la esfera")]
    public float textOffset = 0.6f;

    [Header("Configuracion de Color")]
    [Tooltip("Nombre de la propiedad del shader para cambiar color. Debe ser '_Color' para shader Standard.")]
    public string materialColorField = "_Color";

    // Estado interno
    private bool isPlacedCorrectly = false;
    private PlacementZone targetZone;
    private bool isProcessingPlacement = false;

    // Colores personalizados
    private Color customBlueColor = new Color(0.4f, 0.7f, 1f, 1f); // Azul cielo brillante para spawn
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
    /// </summary>
    private void Update()
    {
        // Forzar actualización de color para mantener estado correcto
        // (el SDK puede intentar sobrescribir nuestros colores)
        if (Time.frameCount % 5 == 0) // Solo cada 5 frames para optimizar
        {
            RefreshCrosshair();
        }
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
    // GESTION DE MATERIALES Y COLORES
    // ============================================================

    // Aplica el material por defecto del nodo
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

    // Cambia el material a "correcto" (verde)
    // Se llama cuando el nodo se coloca correctamente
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

    // Cambia el material a "incorrecto" (rojo) temporalmente
    // Se llama cuando el nodo se coloca en posicion incorrecta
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

    // Se ejecuta cuando el jugador AGARRA el nodo
    // Actualiza el color a AZUL inmediatamente
    public override void GrabBegin(OVRGrabber hand, Collider grabPoint)
    {
        base.GrabBegin(hand, grabPoint);
        
        DebugLog($"🤚 Nodo {logicNode?.nodeValue} AGARRADO");
        
        // Forzar actualizacion de color a AZUL
        RefreshCrosshair();
    }

    // Se ejecuta cuando el jugador SUELTA el nodo
    // OVRGrabbable detecta automaticamente cuando sueltas el objeto
    // Aqui validamos si el nodo esta en una posicion correcta
    public override void GrabEnd(Vector3 linearVelocity, Vector3 angularVelocity)
    {
        // Llamar al metodo del padre
        base.GrabEnd(linearVelocity, angularVelocity);

        DebugLog($"👋 Nodo {logicNode?.nodeValue} SOLTADO");
        
        // Actualizar color segun nueva posicion
        RefreshCrosshair();

        // Si ya esta colocado, no hacer nada
        if (isPlacedCorrectly)
        {
            DebugLog("Nodo ya colocado correctamente, ignorando suelta");
            return;
        }

        DebugLog($"🎯 Nodo {logicNode?.nodeValue} soltado en posicion {transform.position}");

        // Validar posicion (se implementara en Fase 5)
        // Por ahora solo logueamos el evento
        CheckPlacementPosition();
    }

    // ============================================================
    // VALIDACION DE POSICION (FASE 4-5)
    // ============================================================

    // Verifica si el nodo fue soltado en una posicion valida
    // Implementa la validacion completa y notifica al BSTTreeManager
    private void CheckPlacementPosition()
    {
        if (isProcessingPlacement)
        {
            DebugLog("⚠️ Ya estamos procesando una colocacion");
            return;
        }

        if (logicNode == null)
        {
            Debug.LogError("❌ logicNode es null, no se puede validar posicion");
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
            // Si no hay PlacementZone cercana, simplemente dejar el nodo donde esta
            // NO activar feedback de error (solo se activa si el nodo esta dentro de una zona incorrecta)
            DebugLog("ℹ️ No hay PlacementZone cercana - nodo soltado fuera de zona. Permanece en posicion actual.");
            return;
        }

        targetZone = closestZone;
        DebugLog($"📍 PlacementZone mas cercana: nodo {targetZone.GetAssociatedNode()?.nodeValue}");

        // VALIDACION: ¿Es la zona correcta para este nodo?
        bool isCorrectZone = targetZone.ValidateNode(logicNode.nodeValue);

        if (isCorrectZone)
        {
            DebugLog($"✅ ¡CORRECTO! Nodo {logicNode.nodeValue} en la posicion correcta");
            HandleCorrectPlacement();
        }
        else
        {
            // Solo activar feedback de error si el nodo esta DENTRO de una PlacementZone incorrecta
            DebugLog($"❌ INCORRECTO: Nodo {logicNode.nodeValue} colocado en zona del nodo {targetZone.GetAssociatedNode()?.nodeValue}");
            HandleIncorrectPlacement();
        }
    }

    // Maneja la colocacion correcta del nodo
    // Notifica al BSTTreeManager y marca la zona como ocupada
    // Resetea la rotacion a (0, 0, 0)
    private void HandleCorrectPlacement()
    {
        isProcessingPlacement = true;

        // Posicionar exactamente en la zona (snap)
        transform.position = targetZone.transform.position;

        // Resetear rotacion a (0, 0, 0) para que mire al frente
        transform.rotation = Quaternion.identity;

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

    // Maneja la colocacion incorrecta del nodo
    // Inicia secuencia de error (pulsacion + retorno + destruccion)
    // NO notifica al BSTTreeManager hasta el final para evitar spawn duplicado
    private void HandleIncorrectPlacement()
    {
        if (isProcessingPlacement) return;

        isProcessingPlacement = true;
        DebugLog($"❌ Colocacion INCORRECTA detectada para nodo {logicNode?.nodeValue}");

        // NO notificar al BSTTreeManager todavia
        // La notificacion se hara AL FINAL de ErrorFeedbackSequence() antes de destruir

        // Iniciar secuencia de error mejorada
        StartCoroutine(ErrorFeedbackSequence());
    }

    // Marca este nodo como correctamente colocado
    // Bloqueo INMEDIATO + feedback visual
    public void MarkAsPlacedCorrectly()
    {
        // Marcar inmediatamente para evitar multiples validaciones
        isPlacedCorrectly = true;
        
        // Marcar el nodo logico tambien
        if (logicNode != null)
        {
            logicNode.MarkAsPlaced();
        }

        // BLOQUEO INMEDIATO (antes de feedback visual)
        DebugLog($"🔒 BLOQUEANDO nodo {logicNode?.nodeValue} INMEDIATAMENTE...");
        LockNodePermanently();

        DebugLog($"✅ Nodo {logicNode?.nodeValue} BLOQUEADO, iniciando feedback visual...");

        // Iniciar coroutine para feedback visual (2 segundos)
        // NOTA: El nodo ya esta bloqueado, solo mostramos feedback
        StartCoroutine(ShowTemporarySuccessFeedback());
    }

    // Muestra feedback visual de exito (nodo YA esta bloqueado)
    // 1. Aplica material verde
    // 2. Activa particulas verdes
    // 3. Reproduce sonido de exito (opcional)
    // 4. Espera 2 segundos
    //
    // NOTA: El nodo ya fue bloqueado en MarkAsPlacedCorrectly(), este metodo solo muestra feedback
    private IEnumerator ShowTemporarySuccessFeedback()
    {
        // Forzar color verde inmediatamente
        RefreshCrosshair();

        // Aplicar material verde temporal (ahora usa BSTMaterialManager)
        ApplyCorrectMaterial();
        DebugLog($"💚 Material verde aplicado a nodo {logicNode?.nodeValue} (permanente)");

        // Activar particulas de exito si estan asignadas
        if (successParticles != null)
        {
            successParticles.Play();
            DebugLog($"✨ Particulas de exito activadas para nodo {logicNode?.nodeValue}");
        }
        else
        {
            DebugLog($"⚠️ BSTNodeVisual: No hay ParticleSystem asignado en el prefab");
        }

        // Reproducir sonido de exito si esta asignado
        if (audioSource != null && successSound != null)
        {
            audioSource.PlayOneShot(successSound);
            DebugLog($"🔊 Sonido de exito reproducido para nodo {logicNode?.nodeValue}");
        }
        else if (audioSource != null && successSound == null)
        {
            DebugLog($"⚠️ BSTNodeVisual: AudioSource presente pero sin AudioClip asignado (opcional)");
        }

        // Esperar 2 segundos para que el jugador vea el feedback
        yield return new WaitForSeconds(2f);

        DebugLog($"✅ Feedback visual completado para nodo {logicNode?.nodeValue}");
    }

    // Bloquea permanentemente el nodo para que NO pueda ser agarrado nunca mas
    //
    // METODO DE BLOQUEO TRIPLE:
    // 1. Desactiva el script DistanceGrabbable (this.enabled = false)
    // 2. Cambia Layer a 0 "Default" (DistanceGrabber solo detecta Layer 8)
    // 3. Congela completamente el Rigidbody (RigidbodyConstraints.FreezeAll)
    //
    // - this.enabled = false → El script DistanceGrabbable deja de funcionar
    // - Layer 0 → DistanceGrabber NO detecta este objeto (solo detecta Layer 8)
    // - FreezeAll → El Rigidbody no se puede mover de ninguna manera
    private void LockNodePermanently()
    {
        // BLOQUEO 1: Desactivar DistanceGrabbable completamente
        this.enabled = false;
        DebugLog($"   🔒 DistanceGrabbable desactivado (this.enabled = false)");

        // BLOQUEO 2: Cambiar Layer a "Default" (0)
        // DistanceGrabber solo detecta objetos en Layer 8 "Grabbable"
        gameObject.layer = LayerMask.NameToLayer("Default");
        DebugLog($"   🔒 Layer cambiado a 0 (Default) - NO detectable por DistanceGrabber");

        // BLOQUEO 3: Congelar COMPLETAMENTE el Rigidbody
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeAll;  // CONGELAR TODO
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            
            DebugLog($"   🔒 Rigidbody congelado completamente (FreezeAll)");
        }
        else
        {
            Debug.LogWarning($"⚠️ Nodo {logicNode?.nodeValue} no tiene Rigidbody - no se puede congelar fisica");
        }

        DebugLog($"✅ Nodo {logicNode?.nodeValue} BLOQUEADO con 3 metodos (Script OFF + Layer 0 + Freeze)");
    }

    // ============================================================
    // SISTEMA DE ERROR MEJORADO (FASE 2 + 3)
    // ============================================================

    // Secuencia de feedback de error mejorada
    // Pulsacion roja 3s + vibracion haptica + retorno suave al spawn
    private IEnumerator ErrorFeedbackSequence()
    {
        DebugLog($"❌ INICIANDO secuencia de error para nodo {logicNode?.nodeValue}");

        // PASO 1: Bloquear temporalmente el script para evitar agarre
        this.enabled = false;
        DebugLog($"   🔒 Script desactivado temporalmente");

        // PASO 2: Reproducir sonido de error (si esta asignado)
        if (audioSource != null && errorSound != null)
        {
            audioSource.PlayOneShot(errorSound);
            DebugLog($"   🔊 Sonido de error reproducido");
        }

        // PASO 3: VIBRACION HAPTICA (ambos controladores, 0.2s)
        OVRInput.SetControllerVibration(0.5f, 0.5f, OVRInput.Controller.LTouch);
        OVRInput.SetControllerVibration(0.5f, 0.5f, OVRInput.Controller.RTouch);
        DebugLog($"   📳 Vibracion haptica activada (0.2s)");

        // Iniciar coroutine para detener vibracion despues de 0.2s (no bloquea la pulsacion)
        StartCoroutine(StopVibrationAfterDelay(0.2f));

        // PASO 3.5: MOSTRAR UI DE ERROR
        if (errorCanvas != null)
        {
            errorCanvas.SetActive(true);
            DebugLog($"   📝 Canvas de error mostrado");
        }

        // PASO 4: Pulsacion roja durante errorPulseDuration segundos (3s)
        float elapsed = 0f;
        float pulseFrequency = 2f; // 2 pulsaciones por segundo

        while (elapsed < errorPulseDuration)
        {
            elapsed += Time.deltaTime;
            float normalizedTime = elapsed / errorPulseDuration;

            // Calcular pulsacion de color (rojo ↔ rojo oscuro)
            float colorPulse = Mathf.PingPong(Time.time * pulseFrequency, 1f);
            Color currentColor = Color.Lerp(errorRedColor * 0.5f, errorRedColor, colorPulse);

            // Calcular pulsacion de escala (1.0 ↔ errorPulseMaxScale)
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

        // PASO 4.5: OCULTAR UI DE ERROR (despues de pulsacion, antes de retorno)
        if (errorCanvas != null)
        {
            errorCanvas.SetActive(false);
            DebugLog($"   📝 Canvas de error ocultado (fin de pulsacion)");
        }

        // PASO 5: Retorno suave a la posicion de spawn (1s)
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

        // Asegurar posicion final exacta
        transform.position = spawnPosition;
        DebugLog($"   ✅ Nodo retornado a spawn: {spawnPosition}");

        // PASO 6: Restaurar color azul y escala original (mantener feedback visual antes de destruir)
        transform.localScale = originalScale;
        if (nodeMaterial != null && !string.IsNullOrEmpty(materialColorField))
        {
            nodeMaterial.SetColor(materialColorField, customBlueColor);
            DebugLog($"   🎨 Color restaurado a AZUL (pre-destruccion)");
        }

        // PASO 7: DESTRUIR EL NODO (simplifica codigo, evita duplicados)
        DebugLog($"   💥 Destruyendo nodo {logicNode?.nodeValue} despues de animacion de error");
        
        // Notificar al BSTTreeManager AHORA (antes de destruir)
        // Esto hara que el Manager espere 3.05s para spawnear el nuevo nodo
        if (BSTTreeManager.Instance != null && logicNode != null)
        {
            BSTTreeManager.Instance.OnNodePlacedIncorrectly(logicNode);
        }

        // Destruir este nodo
        Destroy(gameObject);
        
        DebugLog($"✅ Secuencia de error COMPLETADA - Nodo destruido");
    }

    // Coroutine auxiliar para detener la vibracion despues de un delay
    // Se ejecuta en paralelo a la pulsacion para no bloquear la animacion
    private IEnumerator StopVibrationAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.LTouch);
        OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.RTouch);
        DebugLog($"   📳 Vibracion haptica detenida");
    }

    // OBSOLETO - REEMPLAZADO POR ErrorFeedbackSequence()
    // Feedback de colocacion incorrecta
    // Aplica material rojo, reproduce sonido de error y destruye el nodo
    [System.Obsolete("Usar ErrorFeedbackSequence() en su lugar", true)]
    public void MarkAsIncorrect()
    {
        if (isProcessingPlacement) return;

        isProcessingPlacement = true;

        // Aplicar material rojo
        ApplyIncorrectMaterial();

        // Reproducir sonido de error si esta asignado
        if (audioSource != null && errorSound != null)
        {
            audioSource.PlayOneShot(errorSound);
            DebugLog($"🔊 Sonido de error reproducido para nodo {logicNode?.nodeValue}");
        }
        else if (audioSource != null && errorSound == null)
        {
            DebugLog($"⚠️ BSTNodeVisual: AudioSource presente pero sin AudioClip de error asignado (opcional)");
        }
        
        DebugLog($"❌ Nodo {logicNode?.nodeValue} colocado INCORRECTAMENTE - sera destruido");

        // Destruir despues de 1 segundo (para que se vea el feedback rojo)
        StartCoroutine(DestroyAfterDelay(1f));
    }

    // Corrutina que destruye el nodo despues de un delay
    // El BSTTreeManager ya fue notificado, solo destruimos el GameObject
    private IEnumerator DestroyAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        DebugLog($"💥 Destruyendo nodo visual {logicNode?.nodeValue}");
        
        Destroy(gameObject);
    }

    // ============================================================
    // ACCESORES PUBLICOS
    // ============================================================

    // Obtiene el nodo logico asociado
    public BSTNode GetLogicNode()
    {
        return logicNode;
    }

    // Verifica si este nodo ya fue colocado correctamente
    public bool IsPlaced()
    {
        return isPlacedCorrectly;
    }

    // ============================================================
    // DEBUG
    // ============================================================

    // Log condicional segun enableDebugLogs
    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[BSTNodeVisual] {message}");
        }
    }

    // Dibuja gizmos para visualizar el nodo en Scene view
    void OnDrawGizmos()
    {
        if (logicNode != null)
        {
            // Color segun estado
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

            // Dibujar linea hacia la posicion objetivo
            if (logicNode.targetPosition != Vector3.zero)
            {
                Gizmos.DrawLine(transform.position, logicNode.targetPosition);
            }
        }
    }
}
