using UnityEngine;
using OculusSampleFramework;

// Script de validacion para verificar configuracion VR Grab
// 
// COMO USAR:
// 1. Crear GameObject vacio en escena
// 2. Agregar este script
// 3. Entrar a Play Mode
// 4. Ver resultados en Console
public class VRGrabConfigurationValidator : MonoBehaviour
{
    [Header("Referencias a validar")]
    [Tooltip("Prefab del nodo BST")]
    public GameObject bstNodePrefab;
    
    [Tooltip("Mano derecha con DistanceGrabber")]
    public GameObject rightHandGrabber;
    
    [Tooltip("Mano izquierda con DistanceGrabber")]
    public GameObject leftHandGrabber;

    private void Start()
    {
        Debug.Log("========================================");
        Debug.Log("🔍 VR GRAB CONFIGURATION VALIDATOR");
        Debug.Log("========================================\n");

        ValidateLayerConfiguration();
        ValidatePrefabConfiguration();
        ValidateHandGrabbers();
        ValidateSceneObjects();

        Debug.Log("\n========================================");
        Debug.Log("✅ VALIDACION COMPLETADA");
        Debug.Log("========================================");
    }

    // ============================================================
    // VALIDACION DE LAYERS
    // ============================================================
    
    private void ValidateLayerConfiguration()
    {
        Debug.Log("📋 1. VALIDACION DE LAYERS\n");

        // Verificar que Layer 8 existe y tiene nombre
        string layer8Name = LayerMask.LayerToName(8);
        
        if (string.IsNullOrEmpty(layer8Name))
        {
            Debug.LogWarning("⚠️ Layer 8 esta vacio (sin nombre)");
            Debug.LogWarning("   ACCION REQUERIDA: Edit → Project Settings → Tags and Layers");
            Debug.LogWarning("   Configurar 'User Layer 8' como 'Grabbable'");
        }
        else
        {
            Debug.Log($"✅ Layer 8: '{layer8Name}'");
            
            if (layer8Name != "Grabbable")
            {
                Debug.LogWarning($"⚠️ Layer 8 tiene nombre '{layer8Name}' en lugar de 'Grabbable'");
                Debug.LogWarning("   Funciona, pero el nombre estandar es 'Grabbable'");
            }
        }

        Debug.Log("");
    }

    // ============================================================
    // VALIDACION DEL PREFAB
    // ============================================================
    
    private void ValidatePrefabConfiguration()
    {
        Debug.Log("📋 2. VALIDACION DEL PREFAB BSTNodePrefab\n");

        if (bstNodePrefab == null)
        {
            Debug.LogWarning("⚠️ bstNodePrefab no asignado en Inspector");
            Debug.LogWarning("   Arrastra 'Assets/Prefabs/BSTSystem/BSTNodePrefab.prefab' al campo");
            Debug.Log("");
            return;
        }

        // Layer
        int layer = bstNodePrefab.layer;
        if (layer == 8)
        {
            Debug.Log($"✅ Layer: {layer} ({LayerMask.LayerToName(layer)})");
        }
        else
        {
            Debug.LogError($"❌ Layer: {layer} (esperado: 8)");
            Debug.LogError("   CRITICO: El prefab debe tener Layer 8 para ser agarrable");
        }

        // DistanceGrabbable
        DistanceGrabbable grabbable = bstNodePrefab.GetComponent<DistanceGrabbable>();
        if (grabbable != null)
        {
            Debug.Log("✅ Componente DistanceGrabbable encontrado");
            
            // NOTA: m_grabPoints es privado, no podemos validarlo directamente
            Debug.Log("ℹ️ GrabPoints: No accesible (campo privado)");
            Debug.Log("   Si el nodo no se agarra, verifica manualmente en Inspector");
            
            // Validar materialColorField (este SI es publico)
            if (!string.IsNullOrEmpty(grabbable.m_materialColorField))
            {
                Debug.Log($"✅ MaterialColorField: '{grabbable.m_materialColorField}'");
            }
            else
            {
                Debug.LogWarning("⚠️ MaterialColorField vacio - No habra highlight visual");
                Debug.LogWarning("   Configura como '_Color' en el prefab");
            }
        }
        else
        {
            Debug.LogError("❌ Componente DistanceGrabbable NO encontrado");
        }

        // Rigidbody
        Rigidbody rb = bstNodePrefab.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Debug.Log($"✅ Rigidbody encontrado");
            Debug.Log($"   - CollisionDetection: {rb.collisionDetectionMode}");
            
            if (rb.collisionDetectionMode != CollisionDetectionMode.ContinuousDynamic)
            {
                Debug.LogWarning($"⚠️ CollisionDetection no es ContinuousDynamic (recomendado para VR)");
            }
        }
        else
        {
            Debug.LogError("❌ Rigidbody NO encontrado - El nodo no tendra fisica");
        }

        Debug.Log("");
    }

    // ============================================================
    // VALIDACION DE MANOS VR
    // ============================================================
    
    private void ValidateHandGrabbers()
    {
        Debug.Log("📋 3. VALIDACION DE DISTANCE GRABBERS\n");

        // Buscar automaticamente si no estan asignados
        if (rightHandGrabber == null)
        {
            rightHandGrabber = GameObject.Find("DistanceGrabHandRight");
        }
        if (leftHandGrabber == null)
        {
            leftHandGrabber = GameObject.Find("DistanceGrabHandLeft");
        }

        // Validar mano derecha
        if (rightHandGrabber != null)
        {
            ValidateHandGrabber(rightHandGrabber, "Derecha");
        }
        else
        {
            Debug.LogError("❌ DistanceGrabHandRight NO encontrado en escena");
            Debug.LogError("   CRITICO: Debe estar bajo RightHandAnchor");
        }

        // Validar mano izquierda
        if (leftHandGrabber != null)
        {
            ValidateHandGrabber(leftHandGrabber, "Izquierda");
        }
        else
        {
            Debug.LogError("❌ DistanceGrabHandLeft NO encontrado en escena");
            Debug.LogError("   CRITICO: Debe estar bajo LeftHandAnchor");
        }

        Debug.Log("");
    }

    private void ValidateHandGrabber(GameObject handObj, string side)
    {
        DistanceGrabber grabber = handObj.GetComponent<DistanceGrabber>();
        
        if (grabber != null)
        {
            Debug.Log($"✅ Mano {side}: DistanceGrabber encontrado");
            
            // NOTA: m_grabVolumes y m_maxGrabDistance son privados
            Debug.Log($"   ℹ️ GrabVolumes: No accesibles (campos privados)");
            Debug.Log($"   ℹ️ MaxGrabDistance: No accesible (campo privado)");
            Debug.Log($"   Si no funciona el agarre, verifica configuracion en Inspector");
        }
        else
        {
            Debug.LogError($"❌ Mano {side}: DistanceGrabber NO encontrado");
        }
    }

    // ============================================================
    // VALIDACION DE OBJETOS EN ESCENA
    // ============================================================
    
    private void ValidateSceneObjects()
    {
        Debug.Log("📋 4. VALIDACION DE OBJETOS EN ESCENA\n");

        // Buscar todos los BSTNodeVisual
        BSTNodeVisual[] nodes = FindObjectsOfType<BSTNodeVisual>();
        
        if (nodes.Length == 0)
        {
            Debug.Log("ℹ️ No hay nodos BST en la escena (normal antes de spawn)");
        }
        else
        {
            Debug.Log($"ℹ️ Encontrados {nodes.Length} nodos BST en escena:");
            
            int correctLayer = 0;
            int incorrectLayer = 0;
            
            foreach (BSTNodeVisual node in nodes)
            {
                if (node.gameObject.layer == 8)
                {
                    correctLayer++;
                    Debug.Log($"   ✅ {node.gameObject.name} - Layer 8");
                }
                else
                {
                    incorrectLayer++;
                    Debug.LogError($"   ❌ {node.gameObject.name} - Layer {node.gameObject.layer} (debe ser 8)");
                }
            }
            
            Debug.Log($"\n   Resumen: {correctLayer} correctos, {incorrectLayer} incorrectos");
        }

        // Buscar GrabManager
        GrabManager grabManager = FindObjectOfType<GrabManager>();
        if (grabManager != null)
        {
            Debug.Log($"✅ GrabManager encontrado: {grabManager.gameObject.name}");
        }
        else
        {
            Debug.LogWarning("⚠️ GrabManager NO encontrado en escena");
            Debug.LogWarning("   Puede funcionar sin el, pero es recomendable tenerlo");
        }

        Debug.Log("");
    }
}
{
    [Header("Referencias a validar")]
    [Tooltip("Prefab del nodo BST")]
    public GameObject bstNodePrefab;
    
    [Tooltip("Mano derecha con DistanceGrabber")]
    public GameObject rightHandGrabber;
    
    [Tooltip("Mano izquierda con DistanceGrabber")]
    public GameObject leftHandGrabber;

    private void Start()
    {
        Debug.Log("========================================");
        Debug.Log("🔍 VR GRAB CONFIGURATION VALIDATOR");
        Debug.Log("========================================\n");

        ValidateLayerConfiguration();
        ValidatePrefabConfiguration();
        ValidateHandGrabbers();
        ValidateSceneObjects();

        Debug.Log("\n========================================");
        Debug.Log("✅ VALIDACIÓN COMPLETADA");
        Debug.Log("========================================");
    }

    // ============================================================
    // VALIDACIÓN DE LAYERS
    // ============================================================
    
    private void ValidateLayerConfiguration()
    {
        Debug.Log("📋 1. VALIDACIÓN DE LAYERS\n");

        // Verificar que Layer 8 existe y tiene nombre
        string layer8Name = LayerMask.LayerToName(8);
        
        if (string.IsNullOrEmpty(layer8Name))
        {
            Debug.LogWarning("⚠️ Layer 8 está vacío (sin nombre)");
            Debug.LogWarning("   ACCIÓN REQUERIDA: Edit → Project Settings → Tags and Layers");
            Debug.LogWarning("   Configurar 'User Layer 8' como 'Grabbable'");
        }
        else
        {
            Debug.Log($"✅ Layer 8: '{layer8Name}'");
            
            if (layer8Name != "Grabbable")
            {
                Debug.LogWarning($"⚠️ Layer 8 tiene nombre '{layer8Name}' en lugar de 'Grabbable'");
                Debug.LogWarning("   Funciona, pero el nombre estándar es 'Grabbable'");
            }
        }

        Debug.Log("");
    }

    // ============================================================
    // VALIDACIÓN DEL PREFAB
    // ============================================================
    
    private void ValidatePrefabConfiguration()
    {
        Debug.Log("📋 2. VALIDACIÓN DEL PREFAB BSTNodePrefab\n");

        if (bstNodePrefab == null)
        {
            Debug.LogWarning("⚠️ bstNodePrefab no asignado en Inspector");
            Debug.LogWarning("   Arrastra 'Assets/Prefabs/BSTSystem/BSTNodePrefab.prefab' al campo");
            Debug.Log("");
            return;
        }

        // Layer
        int layer = bstNodePrefab.layer;
        if (layer == 8)
        {
            Debug.Log($"✅ Layer: {layer} ({LayerMask.LayerToName(layer)})");
        }
        else
        {
            Debug.LogError($"❌ Layer: {layer} (esperado: 8)");
            Debug.LogError("   CRÍTICO: El prefab debe tener Layer 8 para ser agarrable");
        }

        // DistanceGrabbable
        DistanceGrabbable grabbable = bstNodePrefab.GetComponent<DistanceGrabbable>();
        if (grabbable != null)
        {
            Debug.Log("✅ Componente DistanceGrabbable encontrado");
            
            // NOTA: m_grabPoints es privado, no podemos validarlo directamente
            Debug.Log("ℹ️ GrabPoints: No accesible (campo privado)");
            Debug.Log("   Si el nodo no se agarra, verifica manualmente en Inspector");
            
            // Validar materialColorField (este SÍ es público)
            if (!string.IsNullOrEmpty(grabbable.m_materialColorField))
            {
                Debug.Log($"✅ MaterialColorField: '{grabbable.m_materialColorField}'");
            }
            else
            {
                Debug.LogWarning("⚠️ MaterialColorField vacío - No habrá highlight visual");
                Debug.LogWarning("   Configura como '_Color' en el prefab");
            }
        }
        else
        {
            Debug.LogError("❌ Componente DistanceGrabbable NO encontrado");
        }

        // Rigidbody
        Rigidbody rb = bstNodePrefab.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Debug.Log($"✅ Rigidbody encontrado");
            Debug.Log($"   - CollisionDetection: {rb.collisionDetectionMode}");
            
            if (rb.collisionDetectionMode != CollisionDetectionMode.ContinuousDynamic)
            {
                Debug.LogWarning($"⚠️ CollisionDetection no es ContinuousDynamic (recomendado para VR)");
            }
        }
        else
        {
            Debug.LogError("❌ Rigidbody NO encontrado - El nodo no tendrá física");
        }

        Debug.Log("");
    }

    // ============================================================
    // VALIDACIÓN DE MANOS VR
    // ============================================================
    
    private void ValidateHandGrabbers()
    {
        Debug.Log("📋 3. VALIDACIÓN DE DISTANCE GRABBERS\n");

        // Buscar automáticamente si no están asignados
        if (rightHandGrabber == null)
        {
            rightHandGrabber = GameObject.Find("DistanceGrabHandRight");
        }
        if (leftHandGrabber == null)
        {
            leftHandGrabber = GameObject.Find("DistanceGrabHandLeft");
        }

        // Validar mano derecha
        if (rightHandGrabber != null)
        {
            ValidateHandGrabber(rightHandGrabber, "Derecha");
        }
        else
        {
            Debug.LogError("❌ DistanceGrabHandRight NO encontrado en escena");
            Debug.LogError("   CRÍTICO: Debe estar bajo RightHandAnchor");
        }

        // Validar mano izquierda
        if (leftHandGrabber != null)
        {
            ValidateHandGrabber(leftHandGrabber, "Izquierda");
        }
        else
        {
            Debug.LogError("❌ DistanceGrabHandLeft NO encontrado en escena");
            Debug.LogError("   CRÍTICO: Debe estar bajo LeftHandAnchor");
        }

        Debug.Log("");
    }

    private void ValidateHandGrabber(GameObject handObj, string side)
    {
        DistanceGrabber grabber = handObj.GetComponent<DistanceGrabber>();
        
        if (grabber != null)
        {
            Debug.Log($"✅ Mano {side}: DistanceGrabber encontrado");
            
            // NOTA: m_grabVolumes y m_maxGrabDistance son privados
            Debug.Log($"   ℹ️ GrabVolumes: No accesibles (campos privados)");
            Debug.Log($"   ℹ️ MaxGrabDistance: No accesible (campo privado)");
            Debug.Log($"   Si no funciona el agarre, verifica configuración en Inspector");
        }
        else
        {
            Debug.LogError($"❌ Mano {side}: DistanceGrabber NO encontrado");
        }
    }

    // ============================================================
    // VALIDACIÓN DE OBJETOS EN ESCENA
    // ============================================================
    
    private void ValidateSceneObjects()
    {
        Debug.Log("📋 4. VALIDACIÓN DE OBJETOS EN ESCENA\n");

        // Buscar todos los BSTNodeVisual
        BSTNodeVisual[] nodes = FindObjectsOfType<BSTNodeVisual>();
        
        if (nodes.Length == 0)
        {
            Debug.Log("ℹ️ No hay nodos BST en la escena (normal antes de spawn)");
        }
        else
        {
            Debug.Log($"ℹ️ Encontrados {nodes.Length} nodos BST en escena:");
            
            int correctLayer = 0;
            int incorrectLayer = 0;
            
            foreach (BSTNodeVisual node in nodes)
            {
                if (node.gameObject.layer == 8)
                {
                    correctLayer++;
                    Debug.Log($"   ✅ {node.gameObject.name} - Layer 8");
                }
                else
                {
                    incorrectLayer++;
                    Debug.LogError($"   ❌ {node.gameObject.name} - Layer {node.gameObject.layer} (debe ser 8)");
                }
            }
            
            Debug.Log($"\n   Resumen: {correctLayer} correctos, {incorrectLayer} incorrectos");
        }

        // Buscar GrabManager
        GrabManager grabManager = FindObjectOfType<GrabManager>();
        if (grabManager != null)
        {
            Debug.Log($"✅ GrabManager encontrado: {grabManager.gameObject.name}");
        }
        else
        {
            Debug.LogWarning("⚠️ GrabManager NO encontrado en escena");
            Debug.LogWarning("   Puede funcionar sin él, pero es recomendable tenerlo");
        }

        Debug.Log("");
    }
}
