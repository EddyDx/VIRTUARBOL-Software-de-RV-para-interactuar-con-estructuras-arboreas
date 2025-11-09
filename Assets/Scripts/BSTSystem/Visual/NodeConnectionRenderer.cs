using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Renderizador de conexiones visuales entre nodos BST
// Dibuja lineas 3D entre nodo padre e hijo usando LineRenderer
// Aplica colores: cyan para izquierda, magenta para derecha
public class NodeConnectionRenderer : MonoBehaviour
{
    [Header("Conexion")]
    [Tooltip("Nodo padre (origen de la linea)")]
    public BSTNode parentNode;

    [Tooltip("Nodo hijo (destino de la linea)")]
    public BSTNode childNode;

    [Tooltip("true = hijo izquierdo (cyan), false = hijo derecho (magenta)")]
    public bool isLeftConnection = true;

    // Componente que dibuja la linea
    private LineRenderer lineRenderer;

    // Colores para las conexiones
    private Color leftChildColor = new Color(0f, 1f, 1f, 1f); // Cyan
    private Color rightChildColor = new Color(1f, 0f, 1f, 1f); // Magenta

    // Configuracion de grosor y emision
    private float lineWidth = 0.03f;
    private bool emissionEnabled = true;
    private float emissionIntensity = 1.5f;

    [Header("Debug")]
    [Tooltip("Mostrar logs de debug")]
    public bool enableDebugLogs = true;

    // Crea y configura el LineRenderer
    void Awake()
    {
        lineRenderer = gameObject.GetComponent<LineRenderer>();
        
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
            DebugLog("📊 LineRenderer creado automaticamente");
        }

        ConfigureLineRenderer();
    }

    // Configura propiedades visuales del LineRenderer
    private void ConfigureLineRenderer()
    {
        if (lineRenderer == null) return;

        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;
        lineRenderer.positionCount = 2;

        // Material con shader Standard para soporte de emision
        if (lineRenderer.material == null)
        {
            Material lineMaterial = new Material(Shader.Find("Standard"));
            lineRenderer.material = lineMaterial;
            DebugLog("🎨 Material Standard creado para LineRenderer con soporte de emision");
        }

        lineRenderer.useWorldSpace = true;
        lineRenderer.enabled = true;

        DebugLog("✅ LineRenderer configurado correctamente");
    }

    // Inicializa la conexion entre dos nodos
    public void Initialize(BSTNode parent, BSTNode child, bool isLeft, 
                          Color? leftColor = null, Color? rightColor = null,
                          float? width = null, bool? enableEmission = null, float? intensity = null)
    {
        if (parent == null || child == null)
        {
            Debug.LogError("❌ NodeConnectionRenderer: No se puede inicializar con nodos nulos");
            return;
        }

        parentNode = parent;
        childNode = child;
        isLeftConnection = isLeft;

        if (leftColor.HasValue)
        {
            leftChildColor = leftColor.Value;
        }
        if (rightColor.HasValue)
        {
            rightChildColor = rightColor.Value;
        }

        if (width.HasValue)
        {
            lineWidth = width.Value;
            if (lineRenderer != null)
            {
                lineRenderer.startWidth = lineWidth;
                lineRenderer.endWidth = lineWidth;
            }
        }

        if (enableEmission.HasValue)
        {
            emissionEnabled = enableEmission.Value;
        }
        if (intensity.HasValue)
        {
            emissionIntensity = intensity.Value;
        }

        ApplyConnectionColor();
        UpdateConnectionPositions();

        if (parent.visualTransform != null && child.visualTransform != null)
        {
            Vector3 parentPos = parent.visualTransform.position;
            Vector3 childPos = child.visualTransform.position;
            DebugLog($"✅ Conexion creada: {parent.nodeValue} → {child.nodeValue} ({(isLeft ? "IZQUIERDA/Cyan" : "DERECHA/Magenta")})");
            DebugLog($"📍 Posiciones INICIALES: Padre {parent.nodeValue} en {parentPos}, Hijo {child.nodeValue} en {childPos}");
        }
        else
        {
            DebugLog($"⚠️ Conexion creada pero visualTransform aun no asignado (se actualizara en Update)");
        }
    }

    // Aplica el color segun tipo de conexion con efecto LED brillante
    private void ApplyConnectionColor()
    {
        if (lineRenderer == null) return;

        Color color = isLeftConnection ? leftChildColor : rightChildColor;

        // Aplicar color a todo el gradiente de la línea
        lineRenderer.startColor = color;
        lineRenderer.endColor = color;

        // CRÍTICO: Configurar el material con color y emisión
        if (lineRenderer.material != null)
        {
            // Aplicar color base
            lineRenderer.material.color = color;

            // Configurar emisión de luz si está habilitada
            if (emissionEnabled)
            {
                // Habilitar emisión en el material
                lineRenderer.material.EnableKeyword("_EMISSION");
                
                // Calcular color de emisión (color base × intensidad)
                Color emissionColor = color * emissionIntensity;
                lineRenderer.material.SetColor("_EmissionColor", emissionColor);
                
                DebugLog($"💡 Emisión habilitada con intensidad {emissionIntensity}");
            }
            else
            {
                // Deshabilitar emisión
                lineRenderer.material.DisableKeyword("_EMISSION");
                lineRenderer.material.SetColor("_EmissionColor", Color.black);
                
                DebugLog($"🔌 Emisión deshabilitada");
            }
        }

        DebugLog($"🎨 Color aplicado: {(isLeftConnection ? "CYAN (izquierda)" : "MAGENTA (derecha)")}");
    }

    /// <summary>
    /// Actualiza las posiciones de inicio y fin de la línea.
    /// FASE 7: Conecta la posición del padre con la posición del hijo.
    /// </summary>
    public void UpdateConnectionPositions()
    {
        if (lineRenderer == null || parentNode == null || childNode == null) return;

        // CRÍTICO: Usar visualTransform (el GameObject que se mueve en 3D)
        // NO usar parentNode.transform (que es el BSTNode lógico en 0,0,0)
        Transform parentVisual = parentNode.visualTransform;
        Transform childVisual = childNode.visualTransform;

        if (parentVisual == null || childVisual == null) return;

        Vector3 parentPosition = parentVisual.position;
        Vector3 childPosition = childVisual.position;

        // Actualizar posiciones del LineRenderer
        lineRenderer.SetPosition(0, parentPosition); // Inicio (padre)
        lineRenderer.SetPosition(1, childPosition);   // Fin (hijo)

        // NOTA: NO usar DebugLog aquí porque Update() se ejecuta cada frame (60+ veces/segundo)
        // Solo loguear cuando se crea la conexión inicialmente
    }

    // ============================================================
    // UPDATE (opcional)
    // ============================================================

    /// <summary>
    /// Update se ejecuta cada frame.
    /// FASE 7: Actualiza posiciones para asegurar que las líneas sigan a los nodos.
    /// </summary>
    void Update()
    {
        // CRÍTICO: Actualizar constantemente para capturar posiciones correctas
        // Los nodos pueden tardar frames en llegar a su posición final
        UpdateConnectionPositions();
    }

    // ============================================================
    // MÉTODOS PÚBLICOS (MEJORA 3)
    // ============================================================

    /// <summary>
    /// MEJORA 3: Obtiene el nodo hijo asociado a esta conexión.
    /// </summary>
    /// <returns>Nodo hijo</returns>
    public BSTNode GetChildNode()
    {
        return childNode;
    }

    /// <summary>
    /// MEJORA 3: Actualiza las posiciones de la conexión con nuevas coordenadas.
    /// </summary>
    /// <param name="startPos">Nueva posición de inicio (padre)</param>
    /// <param name="endPos">Nueva posición de fin (hijo)</param>
    public void UpdatePositions(Vector3 startPos, Vector3 endPos)
    {
        if (lineRenderer == null) return;

        lineRenderer.SetPosition(0, startPos);
        lineRenderer.SetPosition(1, endPos);
    }

    // Actualiza colores de las conexiones dinamicamente
    public void UpdateColors(Color newLeftColor, Color newRightColor)
    {
        leftChildColor = newLeftColor;
        rightChildColor = newRightColor;
        ApplyConnectionColor();
        DebugLog($"🎨 Colores actualizados dinamicamente");
    }

    // Actualiza grosor de la linea
    public void UpdateLineWidth(float newWidth)
    {
        lineWidth = newWidth;
        if (lineRenderer != null)
        {
            lineRenderer.startWidth = lineWidth;
            lineRenderer.endWidth = lineWidth;
        }
        DebugLog($"📏 Grosor actualizado a {lineWidth:F3}m");
    }

    // Actualiza la configuracion de emision de luz
    public void UpdateEmission(bool enabled, float intensity)
    {
        emissionEnabled = enabled;
        emissionIntensity = intensity;
        ApplyConnectionColor();
        DebugLog($"💡 Emision actualizada: {(enabled ? "ON" : "OFF")}, Intensidad: {intensity:F2}");
    }

    // Metodo auxiliar para logs con prefijo del script
    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[NodeConnectionRenderer] {message}");
        }
    }
}
