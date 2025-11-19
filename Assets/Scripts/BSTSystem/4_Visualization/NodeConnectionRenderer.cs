using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// FASE 7: Renderizador de conexiones visuales entre nodos BST.
/// 
/// RESPONSABILIDADES:
/// 1. Crear LineRenderer entre nodo padre e hijo
/// 2. Actualizar posiciones de línea dinámicamente
/// 3. Aplicar colores según tipo de conexión (cyan=izquierda, magenta=derecha)
/// 
/// PARA PRINCIPIANTES:
/// - LineRenderer dibuja líneas en 3D entre dos puntos
/// - Se crea un GameObject con LineRenderer por cada conexión padre-hijo
/// - Las líneas se actualizan si los nodos se mueven (aunque en nuestro caso son fijos)
/// </summary>
public class NodeConnectionRenderer : MonoBehaviour
{
    // ============================================================
    // REFERENCIAS (asignadas automáticamente)
    // ============================================================
    
    /// <summary>
    /// Referencia al nodo padre (origen de la línea)
    /// </summary>
    [Header("Conexión")]
    [Tooltip("Nodo padre (origen de la línea)")]
    public BSTNode parentNode;

    /// <summary>
    /// Referencia al nodo hijo (destino de la línea)
    /// </summary>
    [Tooltip("Nodo hijo (destino de la línea)")]
    public BSTNode childNode;

    /// <summary>
    /// ¿Es una conexión hacia el hijo izquierdo?
    /// </summary>
    [Tooltip("true = hijo izquierdo (cyan), false = hijo derecho (magenta)")]
    public bool isLeftConnection = true;

    // ============================================================
    // COMPONENTES
    // ============================================================
    
    /// <summary>
    /// Componente LineRenderer que dibuja la línea
    /// </summary>
    private LineRenderer lineRenderer;

    // ============================================================
    // CONFIGURACIÓN DE COLORES
    // ============================================================
    
    /// <summary>
    /// Color para conexiones hacia el hijo izquierdo (valores menores)
    /// </summary>
    private Color leftChildColor = new Color(0f, 1f, 1f, 1f); // Cyan

    /// <summary>
    /// Color para conexiones hacia el hijo derecho (valores mayores)
    /// </summary>
    private Color rightChildColor = new Color(1f, 0f, 1f, 1f); // Magenta

    // ============================================================
    // CONFIGURACIÓN DE GROSOR Y EMISIÓN
    // ============================================================

    /// <summary>
    /// Grosor (ancho) de la línea en metros
    /// </summary>
    private float lineWidth = 0.03f;

    /// <summary>
    /// ¿Está habilitada la emisión de luz (efecto LED brillante)?
    /// </summary>
    private bool emissionEnabled = true;

    /// <summary>
    /// Intensidad de la emisión de luz (brillo)
    /// </summary>
    private float emissionIntensity = 1.5f;

    // ============================================================
    // DEBUG
    // ============================================================
    
    [Header("Debug")]
    [Tooltip("Mostrar logs de debug")]
    public bool enableDebugLogs = true; // Cambiado a true para testing

    // ============================================================
    // INICIALIZACIÓN
    // ============================================================

    /// <summary>
    /// Awake se ejecuta al crear el objeto.
    /// Aquí creamos y configuramos el LineRenderer.
    /// </summary>
    void Awake()
    {
        // Crear o obtener el componente LineRenderer
        lineRenderer = gameObject.GetComponent<LineRenderer>();
        
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
            DebugLog("📊 LineRenderer creado automáticamente");
        }

        // Configurar propiedades básicas del LineRenderer
        ConfigureLineRenderer();
    }

    /// <summary>
    /// Configura las propiedades visuales del LineRenderer.
    /// FASE 7: Ancho, material, número de puntos, etc.
    /// </summary>
    private void ConfigureLineRenderer()
    {
        if (lineRenderer == null) return;

        // Configurar ancho de la línea (en metros en espacio mundial)
        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;

        // Número de posiciones (2 puntos: inicio y fin)
        lineRenderer.positionCount = 2;

        // IMPORTANTE: Crear material con shader que soporte emisión
        // Usamos "Standard" para soportar emisión de luz
        if (lineRenderer.material == null)
        {
            Material lineMaterial = new Material(Shader.Find("Standard"));
            lineRenderer.material = lineMaterial;
            DebugLog("🎨 Material Standard creado para LineRenderer con soporte de emisión");
        }

        // Usar World Space para posiciones en espacio mundial
        lineRenderer.useWorldSpace = true;

        // Asegurarnos de que la línea sea renderizable
        lineRenderer.enabled = true;

        DebugLog("✅ LineRenderer configurado correctamente");
    }

    // ============================================================
    // MÉTODOS PÚBLICOS (llamados por BSTTreeManager)
    // ============================================================

    /// <summary>
    /// Inicializa la conexión entre dos nodos.
    /// Este método será llamado por BSTTreeManager al crear la conexión.
    /// </summary>
    /// <param name="parent">Nodo padre</param>
    /// <param name="child">Nodo hijo</param>
    /// <param name="isLeft">¿Es hijo izquierdo?</param>
    /// <param name="leftColor">Color para conexiones izquierdas (opcional, usa default si no se proporciona)</param>
    /// <param name="rightColor">Color para conexiones derechas (opcional, usa default si no se proporciona)</param>
    /// <param name="width">Grosor de la línea en metros (opcional)</param>
    /// <param name="enableEmission">¿Habilitar emisión de luz? (opcional)</param>
    /// <param name="intensity">Intensidad de la emisión (opcional)</param>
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

        // Actualizar colores si se proporcionaron
        if (leftColor.HasValue)
        {
            leftChildColor = leftColor.Value;
        }
        if (rightColor.HasValue)
        {
            rightChildColor = rightColor.Value;
        }

        // Actualizar grosor si se proporcionó
        if (width.HasValue)
        {
            lineWidth = width.Value;
            // Aplicar inmediatamente al LineRenderer
            if (lineRenderer != null)
            {
                lineRenderer.startWidth = lineWidth;
                lineRenderer.endWidth = lineWidth;
            }
        }

        // Actualizar configuración de emisión si se proporcionó
        if (enableEmission.HasValue)
        {
            emissionEnabled = enableEmission.Value;
        }
        if (intensity.HasValue)
        {
            emissionIntensity = intensity.Value;
        }

        // Aplicar color según tipo de conexión
        ApplyConnectionColor();

        // Actualizar posiciones iniciales
        UpdateConnectionPositions();

        // Log de diagnóstico ÚNICO al crear la conexión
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

    /// <summary>
    /// Aplica el color correcto según el tipo de conexión.
    /// FASE 7: Cyan para izquierda, Magenta para derecha.
    /// MEJORA: Soporte para emisión de luz (efecto LED brillante).
    /// </summary>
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

    /// <summary>
    /// Actualiza los colores de las conexiones dinámicamente.
    /// Útil cuando se cambian los colores en el Inspector del BSTTreeManager.
    /// </summary>
    /// <param name="newLeftColor">Nuevo color para conexiones izquierdas</param>
    /// <param name="newRightColor">Nuevo color para conexiones derechas</param>
    public void UpdateColors(Color newLeftColor, Color newRightColor)
    {
        leftChildColor = newLeftColor;
        rightChildColor = newRightColor;
        ApplyConnectionColor(); // Aplicar inmediatamente
        DebugLog($"🎨 Colores actualizados dinámicamente");
    }

    /// <summary>
    /// Actualiza el grosor de la línea dinámicamente.
    /// </summary>
    /// <param name="newWidth">Nuevo grosor en metros</param>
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

    /// <summary>
    /// Actualiza la configuración de emisión de luz dinámicamente.
    /// </summary>
    /// <param name="enabled">¿Habilitar emisión?</param>
    /// <param name="intensity">Intensidad de la emisión</param>
    public void UpdateEmission(bool enabled, float intensity)
    {
        emissionEnabled = enabled;
        emissionIntensity = intensity;
        ApplyConnectionColor(); // Aplicar cambios de emisión
        DebugLog($"💡 Emisión actualizada: {(enabled ? "ON" : "OFF")}, Intensidad: {intensity:F2}");
    }

    // ============================================================
    // DEBUG
    // ============================================================

    /// <summary>
    /// Método auxiliar para logs con prefijo del script.
    /// </summary>
    /// <param name="message">Mensaje a mostrar</param>
    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[NodeConnectionRenderer] {message}");
        }
    }
}
