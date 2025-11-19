using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // TextMeshPro para UI

/// <summary>
/// Sistema de control de altura del árbol BST para VR.
/// 
/// PROPÓSITO:
/// Permite ajustar la altura (eje Y) del árbol completo en tiempo real
/// para facilitar el acceso a nodos en niveles profundos durante testing.
/// 
/// USO:
/// 1. Adjuntar este script al Canvas de interfaz UI
/// 2. Conectar botones UI a los métodos públicos RaiseTree() / LowerTree()
/// 3. Opcionalmente conectar slider a OnHeightIncrementChanged()
/// 
/// INTEGRACIÓN:
/// Se comunica con BSTTreeManager para actualizar la altura del árbol.
/// </summary>
public class TreeHeightController : MonoBehaviour
{
    // ============================================================
    // CONFIGURACIÓN (visible en Inspector)
    // ============================================================
    
    [Header("Referencias")]
    [Tooltip("Referencia al BSTTreeManager de la escena")]
    public BSTTreeManager treeManager;

    [Header("Configuración de Incremento")]
    [Tooltip("Cantidad de unidades a subir/bajar por clic (metros)")]
    [Range(0.1f, 2.0f)]
    public float heightIncrement = 0.5f;

    [Header("Límites de Altura")]
    [Tooltip("¿Aplicar límites mínimo/máximo a la altura del árbol?")]
    public bool useLimits = true;

    [Tooltip("Altura mínima permitida (evita árbol bajo el suelo)")]
    [Range(0f, 5f)]
    public float minimumHeight = 0.5f;

    [Tooltip("Altura máxima permitida (evita árbol demasiado alto)")]
    [Range(5f, 15f)]
    public float maximumHeight = 10f;

    [Header("Referencias UI (Opcionales)")]
    [Tooltip("Slider para ajustar el incremento (opcional)")]
    public Slider incrementSlider;

    [Tooltip("TextMeshPro que muestra el valor actual del incremento (opcional)")]
    public TextMeshProUGUI incrementValueText;

    [Tooltip("TextMeshPro que muestra la altura actual del árbol (opcional)")]
    public TextMeshProUGUI currentHeightText;

    [Header("Debug")]
    [Tooltip("Mostrar mensajes en consola")]
    public bool enableDebugLogs = true;

    // ============================================================
    // INICIALIZACIÓN
    // ============================================================

    void Start()
    {
        // Auto-encontrar BSTTreeManager si no está asignado
        if (treeManager == null)
        {
            treeManager = FindObjectOfType<BSTTreeManager>();
            
            if (treeManager == null)
            {
                Debug.LogError("❌ [TreeHeightController] No se encontró BSTTreeManager en la escena!");
                enabled = false;
                return;
            }
            else
            {
                DebugLog($"✅ BSTTreeManager encontrado automáticamente");
            }
        }

        // Configurar slider si existe
        if (incrementSlider != null)
        {
            incrementSlider.minValue = 0.1f;
            incrementSlider.maxValue = 2.0f;
            incrementSlider.value = heightIncrement;
            incrementSlider.onValueChanged.AddListener(OnHeightIncrementChanged);
            
            DebugLog($"✅ Slider de incremento configurado (rango: 0.1-2.0m)");
        }

        // Actualizar textos UI iniciales
        UpdateIncrementText();
        UpdateHeightText();

        DebugLog($"🎮 TreeHeightController inicializado correctamente");
        DebugLog($"   Incremento actual: {heightIncrement}m");
        DebugLog($"   Altura actual del árbol: {treeManager.treeRootPosition.y}m");
    }

    // ============================================================
    // MÉTODOS PÚBLICOS (conectar a botones UI)
    // ============================================================

    /// <summary>
    /// Sube el árbol completo en el eje Y.
    /// Conectar este método al botón "Subir Árbol" en el Inspector.
    /// </summary>
    public void RaiseTree()
    {
        if (treeManager == null)
        {
            Debug.LogError("❌ [TreeHeightController] BSTTreeManager no asignado!");
            return;
        }

        // Calcular nueva altura
        float currentHeight = treeManager.treeRootPosition.y;
        float newHeight = currentHeight + heightIncrement;

        // Aplicar límite máximo si está habilitado
        if (useLimits && newHeight > maximumHeight)
        {
            newHeight = maximumHeight;
            DebugLog($"⚠️ Altura limitada a máximo: {maximumHeight}m");
        }

        // Aplicar nueva altura
        UpdateTreeHeight(newHeight);

        DebugLog($"⬆️ Árbol subido: {currentHeight:F2}m → {newHeight:F2}m (+{heightIncrement}m)");
    }

    /// <summary>
    /// Baja el árbol completo en el eje Y.
    /// Conectar este método al botón "Bajar Árbol" en el Inspector.
    /// </summary>
    public void LowerTree()
    {
        if (treeManager == null)
        {
            Debug.LogError("❌ [TreeHeightController] BSTTreeManager no asignado!");
            return;
        }

        // Calcular nueva altura
        float currentHeight = treeManager.treeRootPosition.y;
        float newHeight = currentHeight - heightIncrement;

        // Aplicar límite mínimo si está habilitado
        if (useLimits && newHeight < minimumHeight)
        {
            newHeight = minimumHeight;
            DebugLog($"⚠️ Altura limitada a mínimo: {minimumHeight}m");
        }

        // Aplicar nueva altura
        UpdateTreeHeight(newHeight);

        DebugLog($"⬇️ Árbol bajado: {currentHeight:F2}m → {newHeight:F2}m (-{heightIncrement}m)");
    }

    /// <summary>
    /// Callback para el slider de incremento.
    /// Conectar automáticamente si incrementSlider está asignado.
    /// </summary>
    /// <param name="newValue">Nuevo valor del slider</param>
    public void OnHeightIncrementChanged(float newValue)
    {
        heightIncrement = newValue;
        UpdateIncrementText();
        
        DebugLog($"🎚️ Incremento ajustado a: {heightIncrement:F2}m");
    }

    /// <summary>
    /// Establece directamente una altura específica.
    /// Útil para testing o reset rápido.
    /// </summary>
    /// <param name="targetHeight">Altura objetivo en metros</param>
    public void SetTreeHeight(float targetHeight)
    {
        if (treeManager == null)
        {
            Debug.LogError("❌ [TreeHeightController] BSTTreeManager no asignado!");
            return;
        }

        // Aplicar límites si están habilitados
        if (useLimits)
        {
            targetHeight = Mathf.Clamp(targetHeight, minimumHeight, maximumHeight);
        }

        UpdateTreeHeight(targetHeight);

        DebugLog($"🎯 Altura establecida directamente a: {targetHeight:F2}m");
    }

    // ============================================================
    // MÉTODOS PRIVADOS (lógica interna)
    // ============================================================

    /// <summary>
    /// Actualiza la altura del árbol y reposiciona todos los elementos.
    /// </summary>
    /// <param name="newHeight">Nueva altura en el eje Y</param>
    private void UpdateTreeHeight(float newHeight)
    {
        // Guardar altura anterior para comparación
        float oldHeight = treeManager.treeRootPosition.y;
        float deltaHeight = newHeight - oldHeight;

        // Actualizar posición raíz del árbol
        Vector3 newRootPosition = treeManager.treeRootPosition;
        newRootPosition.y = newHeight;
        treeManager.treeRootPosition = newRootPosition;

        // Llamar al método público del TreeManager para actualizar altura
        treeManager.UpdateTreeHeight(newHeight, deltaHeight);

        // Actualizar UI
        UpdateHeightText();
    }

    /// <summary>
    /// Actualiza el texto que muestra el valor del incremento.
    /// </summary>
    private void UpdateIncrementText()
    {
        if (incrementValueText != null)
        {
            incrementValueText.text = $"{heightIncrement:F2}m";
        }
    }

    /// <summary>
    /// Actualiza el texto que muestra la altura actual del árbol.
    /// </summary>
    private void UpdateHeightText()
    {
        if (currentHeightText != null && treeManager != null)
        {
            currentHeightText.text = $"Altura: {treeManager.treeRootPosition.y:F2}m";
        }
    }

    /// <summary>
    /// Método auxiliar para logs con prefijo del script.
    /// </summary>
    /// <param name="message">Mensaje a mostrar</param>
    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[TreeHeightController] {message}");
        }
    }

    // ============================================================
    // UPDATE (opcional - actualiza UI cada frame)
    // ============================================================

    void Update()
    {
        // Actualizar texto de altura en tiempo real (por si cambia externamente)
        if (currentHeightText != null && treeManager != null)
        {
            // Solo actualizar si cambió (evita asignaciones innecesarias)
            string newText = $"Altura: {treeManager.treeRootPosition.y:F2}m";
            if (currentHeightText.text != newText)
            {
                currentHeightText.text = newText;
            }
        }
    }

    // ============================================================
    // GIZMOS (visualización en Scene View)
    // ============================================================

    void OnDrawGizmos()
    {
        if (!Application.isPlaying || treeManager == null) return;

        // Dibujar línea horizontal en la altura actual del árbol
        Gizmos.color = Color.yellow;
        Vector3 rootPos = treeManager.treeRootPosition;
        Gizmos.DrawLine(
            rootPos + Vector3.left * 2f,
            rootPos + Vector3.right * 2f
        );

        // Dibujar límites si están habilitados
        if (useLimits)
        {
            Gizmos.color = Color.red;
            
            // Límite mínimo
            Vector3 minPos = new Vector3(rootPos.x, minimumHeight, rootPos.z);
            Gizmos.DrawLine(
                minPos + Vector3.left * 1.5f,
                minPos + Vector3.right * 1.5f
            );

            // Límite máximo
            Vector3 maxPos = new Vector3(rootPos.x, maximumHeight, rootPos.z);
            Gizmos.DrawLine(
                maxPos + Vector3.left * 1.5f,
                maxPos + Vector3.right * 1.5f
            );
        }
    }
}
