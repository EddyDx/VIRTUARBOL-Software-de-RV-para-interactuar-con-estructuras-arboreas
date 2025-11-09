using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Esta zona valida si el jugador coloca correctamente un nodo del BST
// Usa un SphereCollider como trigger para detectar cuando un nodo entra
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

    // Variables para zonas hipotéticas que validan usando el nodo padre
    private bool isHypotheticalZone = false;
    private BSTNode parentNodeForValidation = null;
    private bool isLeftChildZone = false;

    private SphereCollider triggerCollider;
    private Renderer helperRenderer;
    private Material helperMaterial;
    private bool isOccupied = false;
    private bool hasNodeInRange = false;

    [Header("Debug")]
    [Tooltip("Mostrar mensajes en consola para depuración")]
    public bool enableDebugLogs = true;

    // Esta función configura el collider como trigger al crear el objeto
    void Awake()
    {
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

    // Esta función valida la configuración al inicio de la escena
    void Start()
    {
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

    // Esta función inicializa la zona con un nodo específico
    public void Initialize(BSTNode node)
    {
        associatedNode = node;
        transform.position = node.targetPosition;
        gameObject.name = $"PlacementZone_{node.nodeValue}";
        
        DebugLog($"✅ Zona inicializada para nodo {node.nodeValue} en posición {node.targetPosition}");
    }

    // Esta función inicializa una zona hipotética que valida usando el nodo padre
    public void InitializeHypothetical(BSTNode parentNode, bool isLeftChild)
    {
        isHypotheticalZone = true;
        parentNodeForValidation = parentNode;
        isLeftChildZone = isLeftChild;
        associatedNode = null;
        
        string side = isLeftChild ? "LEFT" : "RIGHT";
        gameObject.name = $"PlacementZone_Hypothetical_{parentNode.nodeValue}_{side}";
        
        DebugLog($"✅ Zona HIPOTÉTICA inicializada: {side} de nodo {parentNode.nodeValue}");
    }

    // Esta función se ejecuta cuando un objeto entra en el trigger
    void OnTriggerEnter(Collider other)
    {
        if (isOccupied)
        {
            return;
        }

        hasNodeInRange = true;
        DebugLog($"🔵 Objeto detectado en zona: {other.gameObject.name}");
    }

    // Esta función se ejecuta cuando un objeto sale del trigger
    void OnTriggerExit(Collider other)
    {
        hasNodeInRange = false;
        DebugLog($"🔴 Objeto salió de la zona: {other.gameObject.name}");
    }

    // Esta función valida si un nodo tiene el valor correcto para esta zona
    public bool ValidateNode(int nodeValue)
    {
        bool isCorrect = false;

        if (isHypotheticalZone)
        {
            if (parentNodeForValidation == null)
            {
                Debug.LogError("❌ Zona hipotética sin nodo padre para validación");
                return false;
            }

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

    // Esta función valida que un valor cumpla las reglas BST en todo el camino ancestral
    private bool ValidateBSTPath(int nodeValue, BSTNode parent, bool isLeftChild)
    {
        if (isLeftChild)
        {
            if (nodeValue >= parent.nodeValue)
            {
                DebugLog($"❌ {nodeValue} >= {parent.nodeValue} (padre directo) - FALLÓ");
                return false;
            }
        }
        else
        {
            if (nodeValue <= parent.nodeValue)
            {
                DebugLog($"❌ {nodeValue} <= {parent.nodeValue} (padre directo) - FALLÓ");
                return false;
            }
        }

        BSTNode currentAncestor = parent.parentNode;
        BSTNode previousNode = parent;

        while (currentAncestor != null)
        {
            bool previousWasLeftChild = (currentAncestor.leftChild == previousNode);

            if (previousWasLeftChild)
            {
                if (nodeValue >= currentAncestor.nodeValue)
                {
                    DebugLog($"❌ {nodeValue} >= {currentAncestor.nodeValue} (ancestro) - Viola BST en subárbol izquierdo");
                    return false;
                }
            }
            else
            {
                if (nodeValue <= currentAncestor.nodeValue)
                {
                    DebugLog($"❌ {nodeValue} <= {currentAncestor.nodeValue} (ancestro) - Viola BST en subárbol derecho");
                    return false;
                }
            }

            previousNode = currentAncestor;
            currentAncestor = currentAncestor.parentNode;
        }

        DebugLog($"✅ {nodeValue} cumple reglas BST completas");
        return true;
    }

    // Esta función marca la zona como ocupada después de colocar un nodo
    public void MarkAsOccupied()
    {
        isOccupied = true;
        triggerCollider.enabled = false;
        
        if (helperRenderer != null)
        {
            helperRenderer.enabled = false;
        }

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

    public bool IsOccupied()
    {
        return isOccupied;
    }

    // Esta función crea una esfera semitransparente como ayuda visual
    private void CreateVisualHelper()
    {
        GameObject helperSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        helperSphere.name = "VisualHelper";
        helperSphere.transform.SetParent(transform);
        helperSphere.transform.localPosition = Vector3.zero;
        helperSphere.transform.localScale = Vector3.one * (detectionRadius * 2);

        Destroy(helperSphere.GetComponent<SphereCollider>());
        helperRenderer = helperSphere.GetComponent<Renderer>();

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

    // Esta función cambia el color de la ayuda visual
    public void SetHelperColor(Color color)
    {
        if (helperRenderer != null && helperRenderer.material != null)
        {
            helperRenderer.material.color = color;
        }
    }

    public BSTNode GetAssociatedNode()
    {
        return associatedNode;
    }

    public Vector3 GetTargetPosition()
    {
        return transform.position;
    }

    public bool IsHypotheticalZone()
    {
        return isHypotheticalZone;
    }

    public BSTNode GetParentNodeForValidation()
    {
        return parentNodeForValidation;
    }

    public bool IsLeftChildZone()
    {
        return isLeftChildZone;
    }

    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[PlacementZone] {message}");
        }
    }

    void OnDrawGizmos()
    {
        if (isOccupied)
        {
            Gizmos.color = new Color(0, 1, 0, 0.3f);
        }
        else if (hasNodeInRange)
        {
            Gizmos.color = new Color(1, 1, 0, 0.5f);
        }
        else
        {
            Gizmos.color = new Color(0, 0.5f, 1, 0.3f);
        }

        Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.color = new Color(Gizmos.color.r, Gizmos.color.g, Gizmos.color.b, 0.1f);
        Gizmos.DrawSphere(transform.position, detectionRadius);
    }

    void OnValidate()
    {
        if (triggerCollider != null)
        {
            triggerCollider.radius = detectionRadius;
        }
    }
}
