using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Zona de colocación para validar posiciones de nodos BST
// Cuando el jugador suelta un nodo cerca, valida si es el correcto
// - Correcto: feedback positivo + snap a posición
// - Incorrecto: feedback negativo + destruir nodo
[RequireComponent(typeof(SphereCollider))]
public class PlacementZone : MonoBehaviour
{
    [Header("Configuración de la Zona")]
    [Tooltip("Nodo BST al que pertenece esta zona de colocación")]
    public BSTNode associatedNode;

    [Tooltip("Radio de detección para validar colocación (en metros)")]
    [Range(0.1f, 1f)]
    public float detectionRadius = 0.3f;

    [Tooltip("¿Mostrar ayuda visual semitransparente? (Opción B del diseño)")]
    public bool showVisualHelper = true;

    // Configuración para zonas hipotéticas (posiciones futuras)
    private bool isHypotheticalZone = false;
    private BSTNode parentNodeForValidation = null;
    private bool isLeftChildZone = false;

    // Referencias internas
    private SphereCollider triggerCollider;
    private Renderer helperRenderer;
    private Material helperMaterial;

    // Estado de la zona
    private bool isOccupied = false;
    private bool hasNodeInRange = false;

    [Header("Debug")]
    [Tooltip("Mostrar mensajes en consola para depuración")]
    public bool enableDebugLogs = true;

    // Configuramos el collider como trigger
    void Awake()
    {
        triggerCollider = GetComponent<SphereCollider>();
        
        if (triggerCollider == null)
        {
            triggerCollider = gameObject.AddComponent<SphereCollider>();
            DebugLog("✅ SphereCollider creado automáticamente");
        }

        triggerCollider.isTrigger = true;
        triggerCollider.radius = detectionRadius;

        DebugLog("✅ PlacementZone inicializada");
    }

    // Validamos la configuración al iniciar
    void Start()
    {
        // Validar según tipo de zona (normal o hipotética)
        if (!isHypotheticalZone && associatedNode == null)
        {
            Debug.LogWarning($"⚠️ PlacementZone NORMAL en {gameObject.name} no tiene nodo asociado");
        }
        else if (isHypotheticalZone && parentNodeForValidation == null)
        {
            Debug.LogWarning($"⚠️ PlacementZone HIPOTÉTICA en {gameObject.name} no tiene nodo padre");
        }

        if (showVisualHelper)
        {
            CreateVisualHelper();
        }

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
    // ACCESORES PUBLICOS
    // ============================================================

    // Obtiene el nodo asociado a esta zona
    public BSTNode GetAssociatedNode()
    {
        return associatedNode;
    }

    // Obtiene la posicion correcta donde debe colocarse el nodo
    public Vector3 GetTargetPosition()
    {
        return transform.position;
    }

    // Verifica si esta zona es hipotetica
    public bool IsHypotheticalZone()
    {
        return isHypotheticalZone;
    }

    // Obtiene el nodo padre usado para validacion (solo en zonas hipoteticas)
    public BSTNode GetParentNodeForValidation()
    {
        return parentNodeForValidation;
    }

    // Verifica si esta zona hipotetica es para hijo izquierdo
    public bool IsLeftChildZone()
    {
        return isLeftChildZone;
    }

    // ============================================================
    // DEBUG Y VISUALIZACION
    // ============================================================

    // Metodo helper para logs condicionales
    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[PlacementZone] {message}");
        }
    }

    // Dibuja gizmos en la vista Scene para visualizar la zona
    // Veras una esfera wireframe en el editor
    void OnDrawGizmos()
    {
        // Color segun estado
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

    // Actualiza el radio del trigger cuando se cambia en el Inspector
    // Solo funciona en el editor, no en el juego
    void OnValidate()
    {
        // Actualizar el radio del collider si cambia en el Inspector
        if (triggerCollider != null)
        {
            triggerCollider.radius = detectionRadius;
        }
    }
}
