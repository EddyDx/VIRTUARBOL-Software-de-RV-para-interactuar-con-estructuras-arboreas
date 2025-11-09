using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // TextMeshPro para UI

// Sistema de control de altura del arbol BST para VR
//
// PROPOSITO:
// Permite ajustar la altura (eje Y) del arbol completo en tiempo real
// para facilitar el acceso a nodos en niveles profundos durante testing
//
// USO:
// 1. Adjuntar este script al Canvas de interfaz UI
// 2. Conectar botones UI a los metodos publicos RaiseTree() / LowerTree()
// 3. Opcionalmente conectar slider a OnHeightIncrementChanged()
//
// INTEGRACION:
// Se comunica con BSTTreeManager para actualizar la altura del arbol
public class TreeHeightController : MonoBehaviour
{
    // ============================================================
    // CONFIGURACION (visible en Inspector)
    // ============================================================
    
    [Header("Referencias")]
    [Tooltip("Referencia al BSTTreeManager de la escena")]
    public BSTTreeManager treeManager;

    [Header("Configuracion de Incremento")]
    [Tooltip("Cantidad de unidades a subir/bajar por clic (metros)")]
    [Range(0.1f, 2.0f)]
    public float heightIncrement = 0.5f;

    [Header("Limites de Altura")]
    [Tooltip("¿Aplicar limites minimo/maximo a la altura del arbol?")]
    public bool useLimits = true;

    [Tooltip("Altura minima permitida (evita arbol bajo el suelo)")]
    [Range(0f, 5f)]
    public float minimumHeight = 0.5f;

    [Tooltip("Altura maxima permitida (evita arbol demasiado alto)")]
    [Range(5f, 15f)]
    public float maximumHeight = 10f;

    [Header("Referencias UI (Opcionales)")]
    [Tooltip("Slider para ajustar el incremento (opcional)")]
    public Slider incrementSlider;

    [Tooltip("TextMeshPro que muestra el valor actual del incremento (opcional)")]
    public TextMeshProUGUI incrementValueText;

    [Tooltip("TextMeshPro que muestra la altura actual del arbol (opcional)")]
    public TextMeshProUGUI currentHeightText;

    [Header("Debug")]
    [Tooltip("Mostrar mensajes en consola")]
    public bool enableDebugLogs = true;

    // ============================================================
    // INICIALIZACION
    // ============================================================

    void Start()
    {
        // Auto-encontrar BSTTreeManager si no esta asignado
        if (treeManager == null)
        {
            treeManager = FindObjectOfType<BSTTreeManager>();
            
            if (treeManager == null)
            {
                Debug.LogError("❌ [TreeHeightController] No se encontro BSTTreeManager en la escena!");
                enabled = false;
                return;
            }
            else
            {
                DebugLog($"✅ BSTTreeManager encontrado automaticamente");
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
        DebugLog($"   Altura actual del arbol: {treeManager.treeRootPosition.y}m");
    }

    // ============================================================
    // METODOS PUBLICOS (conectar a botones UI)
    // ============================================================

    // Sube el arbol completo en el eje Y
    // Conectar este metodo al boton "Subir Arbol" en el Inspector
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

        // Aplicar limite maximo si esta habilitado
        if (useLimits && newHeight > maximumHeight)
        {
            newHeight = maximumHeight;
            DebugLog($"⚠️ Altura limitada a maximo: {maximumHeight}m");
        }

        // Aplicar nueva altura
        UpdateTreeHeight(newHeight);

        DebugLog($"⬆️ Arbol subido: {currentHeight:F2}m → {newHeight:F2}m (+{heightIncrement}m)");
    }

    // Baja el arbol completo en el eje Y
    // Conectar este metodo al boton "Bajar Arbol" en el Inspector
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

        // Aplicar limite minimo si esta habilitado
        if (useLimits && newHeight < minimumHeight)
        {
            newHeight = minimumHeight;
            DebugLog($"⚠️ Altura limitada a minimo: {minimumHeight}m");
        }

        // Aplicar nueva altura
        UpdateTreeHeight(newHeight);

        DebugLog($"⬇️ Arbol bajado: {currentHeight:F2}m → {newHeight:F2}m (-{heightIncrement}m)");
    }

    // Callback para el slider de incremento
    // Conectar automaticamente si incrementSlider esta asignado
    public void OnHeightIncrementChanged(float newValue)
    {
        heightIncrement = newValue;
        UpdateIncrementText();
        
        DebugLog($"🎚️ Incremento ajustado a: {heightIncrement:F2}m");
    }

    // Establece directamente una altura especifica
    // Util para testing o reset rapido
    public void SetTreeHeight(float targetHeight)
    {
        if (treeManager == null)
        {
            Debug.LogError("❌ [TreeHeightController] BSTTreeManager no asignado!");
            return;
        }

        // Aplicar limites si estan habilitados
        if (useLimits)
        {
            targetHeight = Mathf.Clamp(targetHeight, minimumHeight, maximumHeight);
        }

        UpdateTreeHeight(targetHeight);

        DebugLog($"🎯 Altura establecida directamente a: {targetHeight:F2}m");
    }

    // ============================================================
    // METODOS PRIVADOS (logica interna)
    // ============================================================

    // Actualiza la altura del arbol y reposiciona todos los elementos
    private void UpdateTreeHeight(float newHeight)
    {
        // Guardar altura anterior para comparacion
        float oldHeight = treeManager.treeRootPosition.y;
        float deltaHeight = newHeight - oldHeight;

        // Actualizar posicion raiz del arbol
        Vector3 newRootPosition = treeManager.treeRootPosition;
        newRootPosition.y = newHeight;
        treeManager.treeRootPosition = newRootPosition;

        // Llamar al metodo publico del TreeManager para actualizar altura
        treeManager.UpdateTreeHeight(newHeight, deltaHeight);

        // Actualizar UI
        UpdateHeightText();
    }

    // Actualiza el texto que muestra el valor del incremento
    private void UpdateIncrementText()
    {
        if (incrementValueText != null)
        {
            incrementValueText.text = $"{heightIncrement:F2}m";
        }
    }

    // Actualiza el texto que muestra la altura actual del arbol
    private void UpdateHeightText()
    {
        if (currentHeightText != null && treeManager != null)
        {
            currentHeightText.text = $"Altura: {treeManager.treeRootPosition.y:F2}m";
        }
    }

    // Metodo auxiliar para logs con prefijo del script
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
            // Solo actualizar si cambio (evita asignaciones innecesarias)
            string newText = $"Altura: {treeManager.treeRootPosition.y:F2}m";
            if (currentHeightText.text != newText)
            {
                currentHeightText.text = newText;
            }
        }
    }

    // ============================================================
    // GIZMOS (visualizacion en Scene View)
    // ============================================================

    void OnDrawGizmos()
    {
        if (!Application.isPlaying || treeManager == null) return;

        // Dibujar linea horizontal en la altura actual del arbol
        Gizmos.color = Color.yellow;
        Vector3 rootPos = treeManager.treeRootPosition;
        Gizmos.DrawLine(
            rootPos + Vector3.left * 2f,
            rootPos + Vector3.right * 2f
        );

        // Dibujar limites si estan habilitados
        if (useLimits)
        {
            Gizmos.color = Color.red;
            
            // Limite minimo
            Vector3 minPos = new Vector3(rootPos.x, minimumHeight, rootPos.z);
            Gizmos.DrawLine(
                minPos + Vector3.left * 1.5f,
                minPos + Vector3.right * 1.5f
            );

            // Limite maximo
            Vector3 maxPos = new Vector3(rootPos.x, maximumHeight, rootPos.z);
            Gizmos.DrawLine(
                maxPos + Vector3.left * 1.5f,
                maxPos + Vector3.right * 1.5f
            );
        }
    }
}
