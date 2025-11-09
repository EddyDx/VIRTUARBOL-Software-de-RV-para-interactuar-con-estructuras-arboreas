using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Renderizador de conexiones visuales entre nodos BST
// Crea LineRenderer entre nodo padre e hijo con colores cyan (izquierda) y magenta (derecha)
public class NodeConnectionRenderer : MonoBehaviour
{
    [Header("Conexión")]
    [Tooltip("Nodo padre (origen de la línea)")]
    public BSTNode parentNode;

    [Tooltip("Nodo hijo (destino de la línea)")]
    public BSTNode childNode;

    [Tooltip("true = hijo izquierdo (cyan), false = hijo derecho (magenta)")]
    public bool isLeftConnection = true;

    private LineRenderer lineRenderer;

    private Color leftChildColor = new Color(0f, 1f, 1f, 1f);
    private Color rightChildColor = new Color(1f, 0f, 1f, 1f);

    [Header("Debug")]
    [Tooltip("Mostrar logs de debug")]
    public bool enableDebugLogs = true;

    void Awake()
    {
        lineRenderer = gameObject.GetComponent<LineRenderer>();
        
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
            DebugLog("📊 LineRenderer creado automáticamente");
        }

        ConfigureLineRenderer();
    }

    // Esta función configura las propiedades visuales del LineRenderer
    private void ConfigureLineRenderer()
    {
        if (lineRenderer == null) return;

        lineRenderer.startWidth = 0.03f;
        lineRenderer.endWidth = 0.03f;

        lineRenderer.positionCount = 2;

        if (lineRenderer.material == null)
        {
            Material lineMaterial = new Material(Shader.Find("Unlit/Color"));
            lineRenderer.material = lineMaterial;
            DebugLog("🎨 Material Unlit/Color creado para LineRenderer");
        }

        lineRenderer.useWorldSpace = true;

        lineRenderer.enabled = true;

        DebugLog("✅ LineRenderer configurado correctamente");
    }

    // Esta función inicializa la conexión entre dos nodos
    // Es llamada por BSTTreeManager al crear la conexión
    public void Initialize(BSTNode parent, BSTNode child, bool isLeft)
    {
        if (parent == null || child == null)
        {
            Debug.LogError("❌ NodeConnectionRenderer: No se puede inicializar con nodos nulos");
            return;
        }

        parentNode = parent;
        childNode = child;
        isLeftConnection = isLeft;

        ApplyConnectionColor();

        UpdateConnectionPositions();

        if (parent.visualTransform != null && child.visualTransform != null)
        {
            Vector3 parentPos = parent.visualTransform.position;
            Vector3 childPos = child.visualTransform.position;
            DebugLog($"✅ Conexión creada: {parent.nodeValue} → {child.nodeValue} ({(isLeft ? "IZQUIERDA/Cyan" : "DERECHA/Magenta")})");
            DebugLog($"📍 Posiciones INICIALES: Padre {parent.nodeValue} en {parentPos}, Hijo {child.nodeValue} en {childPos}");
        }
        else
        {
            DebugLog($"⚠️ Conexión creada pero visualTransform aún no asignado (se actualizará en Update)");
        }
    }

    // Esta función aplica el color correcto según el tipo de conexión
    // Cyan para izquierda, Magenta para derecha
    private void ApplyConnectionColor()
    {
        if (lineRenderer == null) return;

        Color color = isLeftConnection ? leftChildColor : rightChildColor;

        lineRenderer.startColor = color;
        lineRenderer.endColor = color;

        if (lineRenderer.material != null)
        {
            lineRenderer.material.color = color;
        }

        DebugLog($"🎨 Color aplicado: {(isLeftConnection ? "CYAN (izquierda)" : "MAGENTA (derecha)")}");
    }

    // Esta función actualiza las posiciones de inicio y fin de la línea
    // Conecta la posición del padre con la posición del hijo
    public void UpdateConnectionPositions()
    {
        if (lineRenderer == null || parentNode == null || childNode == null) return;

        Transform parentVisual = parentNode.visualTransform;
        Transform childVisual = childNode.visualTransform;

        if (parentVisual == null || childVisual == null) return;

        Vector3 parentPosition = parentVisual.position;
        Vector3 childPosition = childVisual.position;

        lineRenderer.SetPosition(0, parentPosition);
        lineRenderer.SetPosition(1, childPosition);
    }

    // Update actualiza posiciones constantemente para capturar posiciones correctas
    void Update()
    {
        UpdateConnectionPositions();
    }

    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[NodeConnectionRenderer] {message}");
        }
    }
}