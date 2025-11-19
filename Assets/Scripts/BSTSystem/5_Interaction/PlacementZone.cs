using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// FASE 1 (Preparación para Fase 5): Zona de colocación para validar posiciones de nodos BST.
/// 
/// CONCEPTOS:
/// - Cada nodo del árbol tiene una PlacementZone en su posición correcta
/// - Cuando el jugador suelta un nodo cerca, se valida si es el correcto
/// - Si es correcto: feedback positivo + snap a posición
/// - Si es incorrecto: feedback negativo + destruir nodo
/// 
/// COMPONENTES REQUERIDOS:
/// - SphereCollider (configurado como Trigger)
/// - Este script
/// 
/// PARA PRINCIPIANTES:
/// - Un Trigger es un collider que detecta objetos sin bloquear el movimiento
/// - OnTriggerEnter se ejecuta cuando algo entra en el trigger
/// - OnTriggerExit se ejecuta cuando algo sale del trigger
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public class PlacementZone : MonoBehaviour
{
    // ============================================================
    // CONFIGURACIÓN (visible en Inspector)
    // ============================================================
    
    [Header("Configuración de la Zona")]
    [Tooltip("Nodo BST al que pertenece esta zona de colocación")]
    public BSTNode associatedNode;

    [Tooltip("Radio de detección para validar colocación (en metros)")]
    [Range(0.1f, 1f)]
    public float detectionRadius = 0.3f;

    [Tooltip("¿Mostrar ayuda visual semitransparente? (Opción B del diseño)")]
    public bool showVisualHelper = true;

    // ============================================================
    // CONFIGURACIÓN PARA ZONAS HIPOTÉTICAS (FASE 5)
    // ============================================================
    
    /// <summary>
    /// FASE 5: ¿Es esta una zona "hipotética" (sin nodo hijo real en la lista)?
    /// </summary>
    private bool isHypotheticalZone = false;

    /// <summary>
    /// FASE 5: Nodo padre (usado para validación en zonas hipotéticas).
    /// </summary>
    private BSTNode parentNodeForValidation = null;

    /// <summary>
    /// FASE 5: ¿Esta zona hipotética es para hijo izquierdo (true) o derecho (false)?
    /// </summary>
    private bool isLeftChildZone = false;

    // ============================================================
    // REFERENCIAS INTERNAS
    // ============================================================
    
    /// <summary>
    /// Referencia al SphereCollider usado como trigger.
    /// </summary>
    private SphereCollider triggerCollider;

    /// <summary>
    /// Renderer para la esfera de ayuda visual (si está activada).
    /// </summary>
    private Renderer helperRenderer;

    /// <summary>
    /// Material de la esfera de ayuda (se creará en Fase 2).
    /// </summary>
    private Material helperMaterial;

    // ============================================================
    // ESTADO DE LA ZONA
    // ============================================================
    
    /// <summary>
    /// ¿Esta zona ya fue ocupada correctamente?
    /// </summary>
    private bool isOccupied = false;

    /// <summary>
    /// ¿Hay un nodo dentro del área de detección actualmente?
    /// </summary>
    private bool hasNodeInRange = false;

    // ============================================================
    // DEBUG
    // ============================================================
    
    [Header("Debug")]
    [Tooltip("Mostrar mensajes en consola para depuración")]
    public bool enableDebugLogs = true;

    // ============================================================
    // INICIALIZACIÓN
    // ============================================================

    /// <summary>
    /// Awake se ejecuta al crear el objeto.
    /// Aquí configuramos el collider como trigger.
    /// </summary>
    void Awake()
    {
        // Obtener o crear el SphereCollider
        triggerCollider = GetComponent<SphereCollider>();
        
        if (triggerCollider == null)
        {
            triggerCollider = gameObject.AddComponent<SphereCollider>();
            DebugLog("✅ SphereCollider creado automáticamente");
        }

        // IMPORTANTE: Configurarlo como Trigger
        triggerCollider.isTrigger = true;
        triggerCollider.radius = detectionRadius;

        DebugLog("✅ PlacementZone inicializada");
    }

    /// <summary>
    /// Start se ejecuta al inicio de la escena.
    /// Aquí validamos la configuración.
    /// </summary>
    void Start()
    {
        // MEJORA 3 FIX: Validar configuración diferente para zonas normales vs hipotéticas
        if (!isHypotheticalZone && associatedNode == null)
        {
            Debug.LogWarning($"⚠️ PlacementZone NORMAL en {gameObject.name} no tiene nodo asociado");
        }
        else if (isHypotheticalZone && parentNodeForValidation == null)
        {
            Debug.LogWarning($"⚠️ PlacementZone HIPOTÉTICA en {gameObject.name} no tiene nodo padre");
        }

        // Crear ayuda visual si está activada (se implementará en Fase 2)
        if (showVisualHelper)
        {
            CreateVisualHelper();
        }

        // Log diferente según tipo de zona
        if (isHypotheticalZone)
        {
            string side = isLeftChildZone ? "IZQUIERDA" : "DERECHA";
            DebugLog($"PlacementZone HIPOTÉTICA lista: {side} de {parentNodeForValidation?.nodeValue}");
        }
        else
        {
            DebugLog($"PlacementZone lista para nodo: {associatedNode?.nodeValue}");
        }
    }

    // ============================================================
    // INICIALIZACIÓN PÚBLICA (llamada por BSTTreeManager)
    // ============================================================

    /// <summary>
    /// Inicializa la zona de colocación con un nodo específico.
    /// Este método será llamado por BSTTreeManager en Fase 3.
    /// </summary>
    /// <param name="node">Nodo BST asociado a esta zona</param>
    public void Initialize(BSTNode node)
    {
        associatedNode = node;
        
        // Posicionar la zona en la ubicación correcta del nodo
        transform.position = node.targetPosition;
        
        // Nombrar el GameObject para fácil identificación
        gameObject.name = $"PlacementZone_{node.nodeValue}";
        
        DebugLog($"✅ Zona inicializada para nodo {node.nodeValue} en posición {node.targetPosition}");
    }

    /// <summary>
    /// FASE 5 (NUEVO): Inicializa una zona "hipotética" (sin nodo hijo real).
    /// Esta zona validará correctamente según reglas BST usando el nodo padre.
    /// </summary>
    /// <param name="parentNode">Nodo padre</param>
    /// <param name="isLeftChild">True si es zona de hijo izquierdo, False si derecho</param>
    public void InitializeHypothetical(BSTNode parentNode, bool isLeftChild)
    {
        isHypotheticalZone = true;
        parentNodeForValidation = parentNode;
        isLeftChildZone = isLeftChild;
        
        // No hay nodo asociado (es hipotética)
        associatedNode = null;
        
        // Nombrar el GameObject
        string side = isLeftChild ? "LEFT" : "RIGHT";
        gameObject.name = $"PlacementZone_Hypothetical_{parentNode.nodeValue}_{side}";
        
        DebugLog($"✅ Zona HIPOTÉTICA inicializada: {side} de nodo {parentNode.nodeValue}");
    }

    // ============================================================
    // DETECCIÓN DE COLISIONES (Triggers)
    // ============================================================

    /// <summary>
    /// Se ejecuta cuando un objeto ENTRA en el trigger.
    /// PARA PRINCIPIANTES: 
    /// - Unity llama a este método automáticamente
    /// - 'other' es el Collider del objeto que entró
    /// </summary>
    /// <param name="other">Collider del objeto que entró</param>
    void OnTriggerEnter(Collider other)
    {
        // Si la zona ya está ocupada, ignorar
        if (isOccupied)
        {
            return;
        }

        // FASE 5: Aquí se validará si es el nodo correcto
        // Por ahora solo detectamos que algo entró
        hasNodeInRange = true;
        
        DebugLog($"🔵 Objeto detectado en zona: {other.gameObject.name}");
        
        // TODO FASE 5: Validar si es BSTNodeVisual y si es el nodo correcto
    }

    /// <summary>
    /// Se ejecuta cuando un objeto SALE del trigger.
    /// </summary>
    /// <param name="other">Collider del objeto que salió</param>
    void OnTriggerExit(Collider other)
    {
        hasNodeInRange = false;
        DebugLog($"🔴 Objeto salió de la zona: {other.gameObject.name}");
    }

    // ============================================================
    // VALIDACIÓN (se completará en Fase 5)
    // ============================================================

    /// <summary>
    /// Valida si un nodo es el correcto para esta zona.
    /// FASE 5 MEJORADA: Ahora soporta zonas hipotéticas validando según reglas BST.
    /// MEJORA 3 FIX: Valida TODO el camino del árbol, no solo el padre directo.
    /// REGLA NORMAL: Solo el nodo con el valor correcto puede colocarse aquí.
    /// REGLA HIPOTÉTICA: Valor debe cumplir reglas BST de TODO el camino ancestral.
    /// </summary>
    /// <param name="nodeValue">Valor del nodo a validar</param>
    /// <returns>True si es el nodo correcto, False si no</returns>
    public bool ValidateNode(int nodeValue)
    {
        bool isCorrect = false;

        if (isHypotheticalZone)
        {
            // VALIDACIÓN PARA ZONAS HIPOTÉTICAS
            if (parentNodeForValidation == null)
            {
                Debug.LogError("❌ Zona hipotética sin nodo padre para validación");
                return false;
            }

            // MEJORA 3 FIX: Validar contra TODO el camino del árbol
            isCorrect = ValidateBSTPath(nodeValue, parentNodeForValidation, isLeftChildZone);
            
            if (isCorrect)
            {
                string side = isLeftChildZone ? "IZQUIERDA" : "DERECHA";
                DebugLog($"✅ VALIDACIÓN BST COMPLETA: {nodeValue} puede ir en {side} de {parentNodeForValidation.nodeValue}");
            }
            else
            {
                string side = isLeftChildZone ? "IZQUIERDA" : "DERECHA";
                DebugLog($"❌ VALIDACIÓN BST COMPLETA: {nodeValue} NO puede ir en {side} de {parentNodeForValidation.nodeValue}");
            }
        }
        else
        {
            // VALIDACIÓN NORMAL (zona con nodo asociado)
            if (associatedNode == null)
            {
                Debug.LogError("❌ No hay nodo asociado a esta zona");
                return false;
            }

            isCorrect = (nodeValue == associatedNode.nodeValue);
            DebugLog($"🔍 Validación NORMAL: {nodeValue} == {associatedNode.nodeValue}? {isCorrect}");
        }

        return isCorrect;
    }

    /// <summary>
    /// MEJORA 3 FIX: Valida que un valor cumpla las reglas BST en TODO el camino ancestral.
    /// Un nodo puede colocarse en una posición SOLO si cumple las reglas con TODOS sus ancestros.
    /// </summary>
    /// <param name="nodeValue">Valor del nodo a validar</param>
    /// <param name="parent">Nodo padre directo</param>
    /// <param name="isLeftChild">True si sería hijo izquierdo, False si derecho</param>
    /// <returns>True si cumple reglas BST completas, False si no</returns>
    private bool ValidateBSTPath(int nodeValue, BSTNode parent, bool isLeftChild)
    {
        // PASO 1: Validar contra el padre directo
        if (isLeftChild)
        {
            // Debe ser MENOR que el padre
            if (nodeValue >= parent.nodeValue)
            {
                DebugLog($"❌ {nodeValue} >= {parent.nodeValue} (padre directo) - FALLÓ");
                return false;
            }
        }
        else
        {
            // Debe ser MAYOR que el padre
            if (nodeValue <= parent.nodeValue)
            {
                DebugLog($"❌ {nodeValue} <= {parent.nodeValue} (padre directo) - FALLÓ");
                return false;
            }
        }

        // PASO 2: Validar contra TODOS los ancestros
        BSTNode currentAncestor = parent.parentNode;
        BSTNode previousNode = parent;

        while (currentAncestor != null)
        {
            // Determinar si el nodo anterior era hijo izquierdo o derecho
            bool previousWasLeftChild = (currentAncestor.leftChild == previousNode);

            if (previousWasLeftChild)
            {
                // Si venimos del subárbol izquierdo, el nuevo nodo debe ser MENOR que el ancestro
                if (nodeValue >= currentAncestor.nodeValue)
                {
                    DebugLog($"❌ {nodeValue} >= {currentAncestor.nodeValue} (ancestro) - Viola BST en subárbol izquierdo");
                    return false;
                }
            }
            else
            {
                // Si venimos del subárbol derecho, el nuevo nodo debe ser MAYOR que el ancestro
                if (nodeValue <= currentAncestor.nodeValue)
                {
                    DebugLog($"❌ {nodeValue} <= {currentAncestor.nodeValue} (ancestro) - Viola BST en subárbol derecho");
                    return false;
                }
            }

            // Subir al siguiente ancestro
            previousNode = currentAncestor;
            currentAncestor = currentAncestor.parentNode;
        }

        // Si llegamos aquí, cumple TODAS las reglas BST
        DebugLog($"✅ {nodeValue} cumple reglas BST completas");
        return true;
    }

    /// <summary>
    /// Marca esta zona como ocupada (nodo colocado correctamente).
    /// </summary>
    public void MarkAsOccupied()
    {
        isOccupied = true;
        
        // Desactivar el trigger para que no detecte más objetos
        triggerCollider.enabled = false;
        
        // Ocultar la ayuda visual
        if (helperRenderer != null)
        {
            helperRenderer.enabled = false;
        }

        // MEJORA 3 FIX: Manejar zonas hipotéticas (no tienen associatedNode)
        if (isHypotheticalZone && parentNodeForValidation != null)
        {
            string side = isLeftChildZone ? "LEFT" : "RIGHT";
            DebugLog($"🔒 Zona hipotética ocupada - {side} de {parentNodeForValidation.nodeValue}");
        }
        else if (associatedNode != null)
        {
            DebugLog($"🔒 Zona ocupada - Nodo {associatedNode.nodeValue} colocado");
        }
        else
        {
            DebugLog($"⚠️ Zona ocupada pero sin información de nodo");
        }
    }

    /// <summary>
    /// Verifica si esta zona ya está ocupada.
    /// </summary>
    /// <returns>True si hay un nodo colocado, False si está vacía</returns>
    public bool IsOccupied()
    {
        return isOccupied;
    }

    // ============================================================
    // AYUDA VISUAL (FASE 2 COMPLETADA)
    // ============================================================

    /// <summary>
    /// Crea una esfera semitransparente como ayuda visual.
    /// FASE 2: Ahora usa el BSTMaterialManager para aplicar el material correcto.
    /// </summary>
    private void CreateVisualHelper()
    {
        // Crear un GameObject hijo para la esfera visual
        GameObject helperSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        helperSphere.name = "VisualHelper";
        helperSphere.transform.SetParent(transform);
        helperSphere.transform.localPosition = Vector3.zero;
        helperSphere.transform.localScale = Vector3.one * (detectionRadius * 2);

        // Eliminar el collider (solo queremos el visual, no colisión)
        Destroy(helperSphere.GetComponent<SphereCollider>());

        // Obtener el renderer
        helperRenderer = helperSphere.GetComponent<Renderer>();

        // FASE 2: Aplicar material semitransparente desde el MaterialManager
        if (BSTMaterialManager.Instance != null)
        {
            Material helperMaterial = BSTMaterialManager.Instance.GetPlacementHelperMaterial();
            if (helperMaterial != null)
            {
                helperRenderer.material = helperMaterial;
                DebugLog("✅ Material de ayuda visual aplicado desde BSTMaterialManager");
            }
            else
            {
                Debug.LogWarning("⚠️ Material de ayuda visual no disponible en BSTMaterialManager");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ BSTMaterialManager no encontrado. La ayuda visual usará material por defecto.");
        }
        
        DebugLog("✅ Ayuda visual creada con material semitransparente");
    }

    /// <summary>
    /// Actualiza el color de la ayuda visual según el estado.
    /// Se usará en Fase 5 para feedback.
    /// </summary>
    /// <param name="color">Color a aplicar</param>
    public void SetHelperColor(Color color)
    {
        if (helperRenderer != null && helperRenderer.material != null)
        {
            helperRenderer.material.color = color;
        }
    }

    // ============================================================
    // ACCESORES PÚBLICOS
    // ============================================================

    /// <summary>
    /// Obtiene el nodo asociado a esta zona.
    /// </summary>
    /// <returns>Nodo BST asociado</returns>
    public BSTNode GetAssociatedNode()
    {
        return associatedNode;
    }

    /// <summary>
    /// Obtiene la posición correcta donde debe colocarse el nodo.
    /// </summary>
    /// <returns>Posición 3D de la zona</returns>
    public Vector3 GetTargetPosition()
    {
        return transform.position;
    }

    /// <summary>
    /// MEJORA 1: Verifica si esta zona es hipotética.
    /// </summary>
    /// <returns>True si es zona hipotética, False si es normal</returns>
    public bool IsHypotheticalZone()
    {
        return isHypotheticalZone;
    }

    /// <summary>
    /// MEJORA 1: Obtiene el nodo padre usado para validación (solo en zonas hipotéticas).
    /// </summary>
    /// <returns>Nodo padre o null</returns>
    public BSTNode GetParentNodeForValidation()
    {
        return parentNodeForValidation;
    }

    /// <summary>
    /// MEJORA 3 FIX: Verifica si esta zona hipotética es para hijo izquierdo.
    /// </summary>
    /// <returns>True si es zona izquierda, False si es derecha</returns>
    public bool IsLeftChildZone()
    {
        return isLeftChildZone;
    }

    // ============================================================
    // DEBUG Y VISUALIZACIÓN
    // ============================================================

    /// <summary>
    /// Método helper para logs condicionales.
    /// </summary>
    /// <param name="message">Mensaje a imprimir</param>
    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[PlacementZone] {message}");
        }
    }

    /// <summary>
    /// Dibuja gizmos en la vista Scene para visualizar la zona.
    /// PARA PRINCIPIANTES: Verás una esfera wireframe en el editor.
    /// </summary>
    void OnDrawGizmos()
    {
        // Color según estado
        if (isOccupied)
        {
            Gizmos.color = new Color(0, 1, 0, 0.3f); // Verde semitransparente
        }
        else if (hasNodeInRange)
        {
            Gizmos.color = new Color(1, 1, 0, 0.5f); // Amarillo
        }
        else
        {
            Gizmos.color = new Color(0, 0.5f, 1, 0.3f); // Azul semitransparente
        }

        // Dibujar esfera wireframe
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        
        // Dibujar esfera rellena muy transparente
        Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, 0.1f);
        Gizmos.DrawSphere(transform.position, detectionRadius);
    }

    /// <summary>
    /// Actualiza el radio del trigger cuando se cambia en el Inspector.
    /// Solo funciona en el editor, no en el juego.
    /// </summary>
    void OnValidate()
    {
        // Actualizar el radio del collider si cambia en el Inspector
        if (triggerCollider != null)
        {
            triggerCollider.radius = detectionRadius;
        }
    }
}
