using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Gestor de materiales para el sistema BST
//
// RESPONSABILIDADES:
// 1. Crear materiales automaticamente al iniciar la escena
// 2. Guardar materiales en Assets/Material/BSTSystem/
// 3. Proporcionar acceso a los materiales desde otros scripts
//
// - Este script crea materiales por codigo (sin necesidad de crearlos manualmente)
// - Los materiales se guardan en el proyecto para reutilizarlos
// - Usa el patron Singleton para acceso global
public class BSTMaterialManager : MonoBehaviour
{
    // ============================================================
    // SINGLETON PATTERN
    // ============================================================
    
    public static BSTMaterialManager Instance { get; private set; }

    // ============================================================
    // REFERENCIAS A MATERIALES (acceso publico)
    // ============================================================
    
    [Header("Materiales del Sistema BST")]
    [Tooltip("Material por defecto para nodos (azul claro)")]
    public Material nodeMaterialDefault;

    [Tooltip("Material para nodos correctamente colocados (verde)")]
    public Material nodeMaterialCorrect;

    [Tooltip("Material para nodos incorrectos (rojo)")]
    public Material nodeMaterialIncorrect;

    [Tooltip("Material semitransparente para zonas de colocacion (amarillo)")]
    public Material placementZoneHelperMaterial;

    // ============================================================
    // CONFIGURACION DE COLORES
    // ============================================================
    
    [Header("Configuracion de Colores")]
    [Tooltip("Color por defecto de los nodos")]
    public Color defaultNodeColor = new Color(0.3f, 0.6f, 1f, 1f); // Azul claro

    [Tooltip("Color para nodos correctamente colocados")]
    public Color correctNodeColor = new Color(0f, 1f, 0f, 1f); // Verde brillante

    [Tooltip("Color para nodos incorrectos")]
    public Color incorrectNodeColor = new Color(1f, 0f, 0f, 1f); // Rojo

    [Tooltip("Color para ayuda visual de placement zones")]
    public Color placementHelperColor = new Color(1f, 1f, 0f, 0.3f); // Amarillo semitransparente

    // ============================================================
    // CONFIGURACION DE RUTAS
    // ============================================================
    
    private const string MATERIAL_FOLDER_PATH = "Assets/Material/BSTSystem";
    private const string NODE_DEFAULT_NAME = "NodeMaterial_Default.mat";
    private const string NODE_CORRECT_NAME = "NodeMaterial_Correct.mat";
    private const string NODE_INCORRECT_NAME = "NodeMaterial_Incorrect.mat";
    private const string PLACEMENT_HELPER_NAME = "PlacementZoneHelper_Material.mat";

    // ============================================================
    // DEBUG
    // ============================================================
    
    [Header("Debug")]
    [Tooltip("Mostrar logs de creacion de materiales")]
    public bool enableDebugLogs = true;

    [Tooltip("Forzar recreacion de materiales aunque ya existan")]
    public bool forceRecreate = false;

    // ============================================================
    // INICIALIZACION
    // ============================================================

    void Awake()
    {
        // Configurar Singleton
        if (Instance == null)
        {
            Instance = this;
            DebugLog("✅ BSTMaterialManager inicializado");
        }
        else
        {
            Debug.LogWarning("⚠️ Ya existe un BSTMaterialManager. Destruyendo duplicado.");
            Destroy(gameObject);
            return;
        }

        // Crear o cargar materiales
        InitializeMaterials();
    }

    // Inicializa todos los materiales del sistema
    // Intenta cargarlos desde disco, si no existen los crea
    private void InitializeMaterials()
    {
        DebugLog("========================================");
        DebugLog("🎨 INICIALIZANDO MATERIALES BST");
        DebugLog("========================================");

        #if UNITY_EDITOR
        // Asegurar que la carpeta existe
        EnsureMaterialFolderExists();
        #endif

        // Cargar o crear cada material
        nodeMaterialDefault = LoadOrCreateMaterial(NODE_DEFAULT_NAME, defaultNodeColor, false);
        nodeMaterialCorrect = LoadOrCreateMaterial(NODE_CORRECT_NAME, correctNodeColor, false);
        nodeMaterialIncorrect = LoadOrCreateMaterial(NODE_INCORRECT_NAME, incorrectNodeColor, false);
        placementZoneHelperMaterial = LoadOrCreateMaterial(PLACEMENT_HELPER_NAME, placementHelperColor, true);

        DebugLog("========================================");
        DebugLog("✅ MATERIALES INICIALIZADOS CORRECTAMENTE");
        DebugLog("========================================");
    }

    // ============================================================
    // CREACION Y CARGA DE MATERIALES
    // ============================================================

    // Carga un material existente o lo crea si no existe
    // Este metodo busca el material en disco, si no lo encuentra lo crea automaticamente
    private Material LoadOrCreateMaterial(string materialName, Color color, bool transparent)
    {
        string fullPath = $"{MATERIAL_FOLDER_PATH}/{materialName}";
        Material material = null;

        #if UNITY_EDITOR
        // Intentar cargar material existente
        if (!forceRecreate)
        {
            material = AssetDatabase.LoadAssetAtPath<Material>(fullPath);
            
            if (material != null)
            {
                DebugLog($"✅ Material cargado: {materialName}");
                return material;
            }
        }

        // Si no existe o forceRecreate esta activado, crear nuevo material
        DebugLog($"🔨 Creando nuevo material: {materialName}");
        material = CreateMaterial(color, transparent);

        // Guardar en disco
        AssetDatabase.CreateAsset(material, fullPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        DebugLog($"💾 Material guardado en: {fullPath}");
        #else
        // En build (no en editor), crear material en runtime sin guardar
        DebugLog($"⚠️ Ejecutando en build, creando material temporal: {materialName}");
        material = CreateMaterial(color, transparent);
        #endif

        return material;
    }

    // Crea un nuevo material con el color especificado
    // - Standard shader es el shader por defecto de Unity (compatible con iluminacion)
    // - Transparent mode permite ver a traves del material
    private Material CreateMaterial(Color color, bool transparent)
    {
        // Crear material con el shader Standard de Unity
        Material material = new Material(Shader.Find("Standard"));
        
        // Configurar color
        material.color = color;

        // Si es transparente, configurar el rendering mode
        if (transparent)
        {
            // Modo transparente (permite ver a traves)
            material.SetFloat("_Mode", 3); // 3 = Transparent
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;
        }
        else
        {
            // Modo opaco (no transparente)
            material.SetFloat("_Mode", 0); // 0 = Opaque
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            material.SetInt("_ZWrite", 1);
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = -1;
        }

        // Configurar propiedades visuales
        material.SetFloat("_Metallic", 0.2f); // Ligeramente metalico
        material.SetFloat("_Glossiness", 0.6f); // Brillo medio

        return material;
    }

    // ============================================================
    // GESTION DE CARPETAS
    // ============================================================

    #if UNITY_EDITOR
    // Asegura que la carpeta de materiales existe
    // Si no existe, la crea automaticamente
    private void EnsureMaterialFolderExists()
    {
        // Verificar si la carpeta Material existe
        if (!AssetDatabase.IsValidFolder("Assets/Material"))
        {
            AssetDatabase.CreateFolder("Assets", "Material");
            DebugLog("📁 Carpeta creada: Assets/Material");
        }

        // Verificar si la subcarpeta BSTSystem existe
        if (!AssetDatabase.IsValidFolder(MATERIAL_FOLDER_PATH))
        {
            AssetDatabase.CreateFolder("Assets/Material", "BSTSystem");
            DebugLog($"📁 Carpeta creada: {MATERIAL_FOLDER_PATH}");
        }
    }
    #endif

    // ============================================================
    // METODOS PUBLICOS (acceso desde otros scripts)
    // ============================================================

    // Obtiene el material por defecto de los nodos
    // Otros scripts llamaran a este metodo para obtener el material
    // Ejemplo: BSTMaterialManager.Instance.GetDefaultNodeMaterial()
    public Material GetDefaultNodeMaterial()
    {
        return nodeMaterialDefault;
    }

    // Obtiene el material para nodos correctamente colocados (verde)
    public Material GetCorrectNodeMaterial()
    {
        return nodeMaterialCorrect;
    }

    // Obtiene el material para nodos incorrectos (rojo)
    public Material GetIncorrectNodeMaterial()
    {
        return nodeMaterialIncorrect;
    }

    // Obtiene el material para las ayudas visuales de placement zones
    public Material GetPlacementHelperMaterial()
    {
        return placementZoneHelperMaterial;
    }

    // Aplica un material a un renderer especifico
    // UTIL PARA: Cambiar el material de un objeto facilmente
    public void ApplyMaterial(Renderer renderer, Material material)
    {
        if (renderer != null && material != null)
        {
            renderer.material = material;
            DebugLog($"✅ Material aplicado a {renderer.gameObject.name}");
        }
        else
        {
            Debug.LogWarning("⚠️ No se pudo aplicar material: renderer o material es null");
        }
    }

    // Cambia el color de un renderer manteniendo el material
    // UTIL PARA: Feedback temporal sin crear nuevos materiales
    public void ChangeRendererColor(Renderer renderer, Color color)
    {
        if (renderer != null && renderer.material != null)
        {
            renderer.material.color = color;
        }
    }

    // ============================================================
    // DEBUG
    // ============================================================

    // Log condicional segun enableDebugLogs
    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[BSTMaterialManager] {message}");
        }
    }

    // ============================================================
    // EDITOR UTILITIES (solo en Unity Editor)
    // ============================================================

    #if UNITY_EDITOR
    // Boton en el Inspector para recrear todos los materiales
    // Veras un boton en el Inspector que puedes clickear
    [ContextMenu("🔄 Recrear Todos los Materiales")]
    public void RecreateAllMaterials()
    {
        Debug.Log("========================================");
        Debug.Log("🔄 RECREANDO TODOS LOS MATERIALES...");
        Debug.Log("========================================");

        forceRecreate = true;
        InitializeMaterials();
        forceRecreate = false;

        Debug.Log("✅ Materiales recreados exitosamente");
    }

    // Muestra informacion de los materiales en el Inspector
    [ContextMenu("ℹ️ Mostrar Info de Materiales")]
    public void ShowMaterialsInfo()
    {
        Debug.Log("========================================");
        Debug.Log("📊 INFORMACION DE MATERIALES BST");
        Debug.Log("========================================");
        Debug.Log($"NodeMaterialDefault: {(nodeMaterialDefault != null ? "✅ Cargado" : "❌ Null")}");
        Debug.Log($"NodeMaterialCorrect: {(nodeMaterialCorrect != null ? "✅ Cargado" : "❌ Null")}");
        Debug.Log($"NodeMaterialIncorrect: {(nodeMaterialIncorrect != null ? "✅ Cargado" : "❌ Null")}");
        Debug.Log($"PlacementHelperMaterial: {(placementZoneHelperMaterial != null ? "✅ Cargado" : "❌ Null")}");
        Debug.Log("========================================");
    }
    #endif
}
