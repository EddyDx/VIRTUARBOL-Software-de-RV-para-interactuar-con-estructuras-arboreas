using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Gestor Singleton de materiales para el sistema BST
// Crea y guarda materiales automáticamente en Assets/Material/BSTSystem/
public class BSTMaterialManager : MonoBehaviour
{
    public static BSTMaterialManager Instance { get; private set; }

    [Header("Materiales del Sistema BST")]
    [Tooltip("Material por defecto para nodos (azul claro)")]
    public Material nodeMaterialDefault;

    [Tooltip("Material para nodos correctamente colocados (verde)")]
    public Material nodeMaterialCorrect;

    [Tooltip("Material para nodos incorrectos (rojo)")]
    public Material nodeMaterialIncorrect;

    [Tooltip("Material semitransparente para zonas de colocación (amarillo)")]
    public Material placementZoneHelperMaterial;

    [Header("Configuración de Colores")]
    [Tooltip("Color por defecto de los nodos")]
    public Color defaultNodeColor = new Color(0.3f, 0.6f, 1f, 1f);

    [Tooltip("Color para nodos correctamente colocados")]
    public Color correctNodeColor = new Color(0f, 1f, 0f, 1f);

    [Tooltip("Color para nodos incorrectos")]
    public Color incorrectNodeColor = new Color(1f, 0f, 0f, 1f);

    [Tooltip("Color para ayuda visual de placement zones")]
    public Color placementHelperColor = new Color(1f, 1f, 0f, 0.3f);

    private const string MATERIAL_FOLDER_PATH = "Assets/Material/BSTSystem";
    private const string NODE_DEFAULT_NAME = "NodeMaterial_Default.mat";
    private const string NODE_CORRECT_NAME = "NodeMaterial_Correct.mat";
    private const string NODE_INCORRECT_NAME = "NodeMaterial_Incorrect.mat";
    private const string PLACEMENT_HELPER_NAME = "PlacementZoneHelper_Material.mat";

    [Header("Debug")]
    [Tooltip("Mostrar logs de creación de materiales")]
    public bool enableDebugLogs = true;

    [Tooltip("Forzar recreación de materiales aunque ya existan")]
    public bool forceRecreate = false;

    void Awake()
    {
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

        InitializeMaterials();
    }

    // Esta función inicializa todos los materiales del sistema
    // Intenta cargarlos desde disco, si no existen los crea
    private void InitializeMaterials()
    {
        DebugLog("========================================");
        DebugLog("🎨 INICIALIZANDO MATERIALES BST");
        DebugLog("========================================");

        #if UNITY_EDITOR
        EnsureMaterialFolderExists();
        #endif

        nodeMaterialDefault = LoadOrCreateMaterial(NODE_DEFAULT_NAME, defaultNodeColor, false);
        nodeMaterialCorrect = LoadOrCreateMaterial(NODE_CORRECT_NAME, correctNodeColor, false);
        nodeMaterialIncorrect = LoadOrCreateMaterial(NODE_INCORRECT_NAME, incorrectNodeColor, false);
        placementZoneHelperMaterial = LoadOrCreateMaterial(PLACEMENT_HELPER_NAME, placementHelperColor, true);

        DebugLog("========================================");
        DebugLog("✅ MATERIALES INICIALIZADOS CORRECTAMENTE");
        DebugLog("========================================");
    }

    // Esta función carga un material existente o lo crea si no existe
    // Busca el material en disco, si no lo encuentra lo crea automáticamente
    private Material LoadOrCreateMaterial(string materialName, Color color, bool transparent)
    {
        string fullPath = $"{MATERIAL_FOLDER_PATH}/{materialName}";
        Material material = null;

        #if UNITY_EDITOR
        if (!forceRecreate)
        {
            material = AssetDatabase.LoadAssetAtPath<Material>(fullPath);
            
            if (material != null)
            {
                DebugLog($"✅ Material cargado: {materialName}");
                return material;
            }
        }

        DebugLog($"🔨 Creando nuevo material: {materialName}");
        material = CreateMaterial(color, transparent);

        AssetDatabase.CreateAsset(material, fullPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        DebugLog($"💾 Material guardado en: {fullPath}");
        #else
        DebugLog($"⚠️ Ejecutando en build, creando material temporal: {materialName}");
        material = CreateMaterial(color, transparent);
        #endif

        return material;
    }

    // Esta función crea un nuevo material con el color especificado
    // Standard shader es el shader por defecto de Unity compatible con iluminación
    private Material CreateMaterial(Color color, bool transparent)
    {
        Material material = new Material(Shader.Find("Standard"));
        
        material.color = color;

        if (transparent)
        {
            material.SetFloat("_Mode", 3);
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
            material.SetFloat("_Mode", 0);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            material.SetInt("_ZWrite", 1);
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = -1;
        }

        material.SetFloat("_Metallic", 0.2f);
        material.SetFloat("_Glossiness", 0.6f);

        return material;
    }

    #if UNITY_EDITOR
    // Esta función asegura que la carpeta de materiales existe
    // Si no existe, la crea automáticamente
    private void EnsureMaterialFolderExists()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Material"))
        {
            AssetDatabase.CreateFolder("Assets", "Material");
            DebugLog("📁 Carpeta creada: Assets/Material");
        }

        if (!AssetDatabase.IsValidFolder(MATERIAL_FOLDER_PATH))
        {
            AssetDatabase.CreateFolder("Assets/Material", "BSTSystem");
            DebugLog($"📁 Carpeta creada: {MATERIAL_FOLDER_PATH}");
        }
    }
    #endif

    public Material GetDefaultNodeMaterial()
    {
        return nodeMaterialDefault;
    }

    public Material GetCorrectNodeMaterial()
    {
        return nodeMaterialCorrect;
    }

    public Material GetIncorrectNodeMaterial()
    {
        return nodeMaterialIncorrect;
    }

    public Material GetPlacementHelperMaterial()
    {
        return placementZoneHelperMaterial;
    public Material GetPlacementHelperMaterial()
    {
        return placementZoneHelperMaterial;
    }

    // Esta función aplica un material a un renderer específico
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

    // Esta función cambia el color de un renderer manteniendo el material
    public void ChangeRendererColor(Renderer renderer, Color color)
    {
        if (renderer != null && renderer.material != null)
        {
            renderer.material.color = color;
        }
    }

    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[BSTMaterialManager] {message}");
        }
    }

    #if UNITY_EDITOR
    // Botón en el Inspector para recrear todos los materiales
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

    // Muestra información de los materiales en el Inspector
    [ContextMenu("ℹ️ Mostrar Info de Materiales")]
    public void ShowMaterialsInfo()
    {
        Debug.Log("========================================");
        Debug.Log("📊 INFORMACIÓN DE MATERIALES BST");
        Debug.Log("========================================");
        Debug.Log($"NodeMaterialDefault: {(nodeMaterialDefault != null ? "✅ Cargado" : "❌ Null")}");
        Debug.Log($"NodeMaterialCorrect: {(nodeMaterialCorrect != null ? "✅ Cargado" : "❌ Null")}");
        Debug.Log($"NodeMaterialIncorrect: {(nodeMaterialIncorrect != null ? "✅ Cargado" : "❌ Null")}");
        Debug.Log($"PlacementHelperMaterial: {(placementZoneHelperMaterial != null ? "✅ Cargado" : "❌ Null")}");
        Debug.Log("========================================");
    }
    #endif
}