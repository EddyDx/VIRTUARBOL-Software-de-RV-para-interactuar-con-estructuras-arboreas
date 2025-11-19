using System.Collections;
using System.Collections.Generic;
using System.Linq; // Para FirstOrDefault
using UnityEngine;
using BSTSystem.Exercises; // FASE 2.1: Para detectar Exercise en la escena

/// <summary>
/// FASE 1: Controlador principal del sistema de árbol binario de búsqueda (BST).
/// 
/// RESPONSABILIDADES:
/// 1. Generar el árbol BST predefinido con valores fijos
/// 2. Calcular posiciones 3D para cada nodo según reglas BST
/// 3. Gestionar el spawn de nodos (uno por uno)
/// 4. Validar colocación correcta de nodos
/// 
/// PARA PRINCIPIANTES:
/// - Este script debe estar en un GameObject vacío en la escena
/// - Es el "cerebro" que coordina todo el sistema BST
/// - Se ejecuta al iniciar la escena y construye el árbol
/// </summary>
public class BSTTreeManager : MonoBehaviour
{
    // ============================================================
    // SINGLETON PATTERN (solo puede haber un BSTTreeManager)
    // ============================================================
    
    /// <summary>
    /// Instancia única del manager. Permite acceder desde cualquier script con:
    /// BSTTreeManager.Instance
    /// </summary>
    public static BSTTreeManager Instance { get; private set; }

    // ============================================================
    // CONFIGURACIÓN DEL ÁRBOL (visible en Inspector)
    // ============================================================
    
    [Header("Configuración del Árbol BST")]
    [Tooltip("Valores fijos del árbol BST en el orden de inserción. NO modificar para MVP.")]
    public int[] predefinedValues = { 50, 30, 70, 20, 40, 60, 80 };

    [Header("Espaciado entre Nodos (OBSOLETO - Ver Mejora 3)")]
    [Tooltip("OBSOLETO: Ahora se usa baseConnectionDistance y baseConnectionAngle")]
    public float horizontalSpacing = 0.5f;

    [Tooltip("OBSOLETO: Ahora se usa baseConnectionDistance y baseConnectionAngle")]
    public float verticalSpacing = 0.25f;

    [Header("Espaciado Dinámico (MEJORA 3)")]
    [Tooltip("Distancia base de las conexiones entre padre-hijo (metros)")]
    [Range(0.3f, 2f)]
    public float baseConnectionDistance = 0.65f;

    [Tooltip("Ángulo base de inclinación de las conexiones (grados)")]
    [Range(10f, 60f)]
    public float baseConnectionAngle = 30f;

    [Tooltip("OBSOLETO: Ángulo mínimo - ya no se usa para evitar superposiciones en niveles profundos")]
    [Range(1f, 10f)]
    public float minimumAngle = 3f;

    [Header("Posición del Árbol en la Escena")]
    [Tooltip("Posición central donde se ubicará la raíz del árbol")]
    public Vector3 treeRootPosition = new Vector3(0f, 1.5f, 2f);
    
    [Tooltip("Rotación del árbol en el eje Y (para orientarlo en la escena)")]
    [Range(0f, 360f)]
    public float treeRotationY = 0f;
    
    [Tooltip("Rotación de cada nodo individual en el eje Y (orientación visual del nodo)")]
    [Range(0f, 360f)]
    public float nodeRotationY = 0f;

    [Header("Punto de Spawn de Nodos")]
    [Tooltip("Posición donde aparecerán los nodos nuevos (mesa/pedestal)")]
    public Transform spawnPoint;

    [Tooltip("Posición por defecto si no se asigna un spawn point")]
    public Vector3 defaultSpawnPosition = new Vector3(-1f, 1f, 1.5f);

    // ============================================================
    // PREFABS Y RECURSOS (FASE 3)
    // ============================================================
    
    [Header("Prefabs (FASE 3)")]
    [Tooltip("Prefab del nodo BST interactivo")]
    public GameObject nodePrefab;

    [Tooltip("Prefab de la PlacementZone (se creará automáticamente si está vacío)")]
    public GameObject placementZonePrefab;

    [Header("Configuración de Error (FASE 2+3)")]
    [Tooltip("Delay para spawnear nuevo nodo después de error (segundos). 0.05s = casi instantáneo")]
    [Range(0f, 5f)]
    public float errorRespawnDelay = 0.05f;

    [Header("Configuración Global de PlacementZones")]
    [Tooltip("Escala global para todas las PlacementZones (visual sphere helper)")]
    public Vector3 globalPlacementZoneScale = new Vector3(1f, 1f, 1f);

    [Tooltip("Radio de detección global para todas las PlacementZones (en metros)")]
    [Range(0.1f, 1f)]
    public float globalDetectionRadius = 0.3f;

    [Header("Colores de Conexiones (LineRenderers)")]
    [Tooltip("Color de las líneas de conexión hacia el hijo IZQUIERDO (valores menores)")]
    public Color leftConnectionColor = new Color(0f, 1f, 1f, 1f); // Cyan por defecto

    [Tooltip("Color de las líneas de conexión hacia el hijo DERECHO (valores mayores)")]
    public Color rightConnectionColor = new Color(1f, 0f, 1f, 1f); // Magenta por defecto

    [Header("Grosor de Conexiones")]
    [Tooltip("Grosor (ancho) de las líneas de conexión en metros")]
    [Range(0.01f, 0.2f)]
    public float lineWidth = 0.03f; // 3cm por defecto

    [Header("Emisión de Luz (Efecto LED Brillante)")]
    [Tooltip("¿Habilitar efecto de luz brillante en las líneas (como LEDs)?")]
    public bool enableLineEmission = true;

    [Tooltip("Intensidad de la emisión de luz (brillo). Valores altos = más brillante")]
    [Range(0f, 5f)]
    public float emissionIntensity = 1.5f;

    // ============================================================
    // REFERENCIAS INTERNAS (FASE 2.1: Ahora públicas para ejercicios)
    // ============================================================
    
    /// <summary>
    /// Referencia al nodo raíz del árbol (el primer nodo, valor 50).
    /// FASE 2.1: Público para permitir acceso desde Exercise classes.
    /// </summary>
    public BSTNode rootNode;

    /// <summary>
    /// Lista de TODOS los nodos del árbol, en orden de creación.
    /// Útil para iterar sobre todos los nodos.
    /// FASE 2.1: Público para permitir acceso desde Exercise classes.
    /// </summary>
    public List<BSTNode> allNodes = new List<BSTNode>();

    /// <summary>
    /// Lista de todas las PlacementZones creadas (una por cada nodo).
    /// FASE 3: Se crea una zona en la posición correcta de cada nodo.
    /// FASE 2.1: Público para permitir acceso desde Exercise classes.
    /// </summary>
    public List<PlacementZone> allPlacementZones = new List<PlacementZone>();

    /// <summary>
    /// Cola de nodos pendientes de ser spawneados.
    /// El jugador debe colocar los nodos en este orden.
    /// </summary>
    private Queue<BSTNode> nodesToSpawn = new Queue<BSTNode>();

    /// <summary>
    /// Nodo actual que está activo en el spawn point (esperando ser colocado).
    /// </summary>
    private BSTNode currentSpawnedNode;

    /// <summary>
    /// Contador de nodos correctamente colocados.
    /// </summary>
    private int nodesPlacedCount = 0;

    /// <summary>
    /// FASE 7: Lista de todas las conexiones (LineRenderers) entre nodos.
    /// Cada conexión representa una línea entre un nodo padre y un hijo.
    /// FASE 2.1: Público para permitir acceso desde Exercise classes.
    /// </summary>
    public List<NodeConnectionRenderer> allConnections = new List<NodeConnectionRenderer>();

    /// <summary>
    /// MEJORA 3: Profundidad máxima anterior del árbol (para detectar nuevos niveles).
    /// </summary>
    private int previousMaxDepth = 0;

    // ============================================================
    // DEBUG (para visualizar en consola)
    // ============================================================
    
    [Header("Debug")]
    [Tooltip("Mostrar mensajes detallados en consola durante el desarrollo")]
    public bool enableDebugLogs = true;

    // ============================================================
    // INICIALIZACIÓN DE UNITY
    // ============================================================

    /// <summary>
    /// Awake se ejecuta ANTES que Start. 
    /// Aquí configuramos el Singleton.
    /// </summary>
    void Awake()
    {
        // PATRÓN SINGLETON: aseguramos que solo haya una instancia
        if (Instance == null)
        {
            Instance = this;
            DebugLog("✅ BSTTreeManager inicializado como Singleton");
        }
        else
        {
            Debug.LogWarning("⚠️ Ya existe un BSTTreeManager. Destruyendo duplicado.");
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Start se ejecuta al inicio de la escena.
    /// FASE 2.1: Ahora detecta si existe un Exercise y delega la construcción.
    /// </summary>
    void Start()
    {
        DebugLog("========================================");
        DebugLog("🌳 INICIANDO BSTTreeManager");
        DebugLog("========================================");
        
        // FASE 2.1: Detectar si existe un Exercise en la escena
        ExerciseBase exercise = FindObjectOfType<ExerciseBase>();
        
        if (exercise != null)
        {
            DebugLog("✅ Exercise detectado. Delegando construcción del árbol...");
            DebugLog($"   Exercise: {exercise.exerciseName}");
            DebugLog("========================================");
            // NO construir el árbol aquí, lo hará el Exercise
            return;
        }
        
        // Si NO hay Exercise, construir automáticamente (backward compatibility)
        DebugLog("ℹ️ No se detectó Exercise. Construyendo árbol automáticamente...");

        // PASO 1: Validar configuración
        if (!ValidateConfiguration())
        {
            Debug.LogError("❌ Error en configuración del BSTTreeManager. Revisa el Inspector.");
            return;
        }

        // PASO 2: Construir el árbol completo en memoria
        BuildBSTTree();

        // PASO 3: Calcular posiciones 3D de todos los nodos
        CalculateNodePositions();

        // PASO 4 (FASE 5 - MODIFICADO): Crear solo PlacementZone de la RAÍZ
        // Las zonas de los hijos se crearán dinámicamente cuando se coloque el padre
        CreateInitialPlacementZone();

        // PASO 5 (FASE 4): Preparar cola de spawn y spawnear el primer nodo
        PrepareSpawnQueue();

        DebugLog("========================================");
        DebugLog("✅ ÁRBOL BST CONSTRUIDO EXITOSAMENTE");
        DebugLog($"Total de nodos: {allNodes.Count}");
        DebugLog($"Total de PlacementZones: {allPlacementZones.Count}");
        DebugLog("========================================");
    }

    // ============================================================
    // CONSTRUCCIÓN DEL ÁRBOL BST
    // ============================================================

    /// <summary>
    /// Valida que la configuración sea correcta antes de construir el árbol.
    /// </summary>
    /// <returns>True si todo está OK, False si hay errores</returns>
    private bool ValidateConfiguration()
    {
        // Verificar que haya valores predefinidos
        if (predefinedValues == null || predefinedValues.Length == 0)
        {
            Debug.LogError("❌ No hay valores predefinidos en el array 'predefinedValues'");
            return false;
        }

        // Verificar que el espaciado sea válido
        if (horizontalSpacing <= 0 || verticalSpacing <= 0)
        {
            Debug.LogError("❌ El espaciado horizontal y vertical debe ser mayor a 0");
            return false;
        }

        // FASE 3: Verificar que el prefab del nodo esté asignado
        if (nodePrefab == null)
        {
            Debug.LogError("❌ No se ha asignado el prefab del nodo BST en el Inspector. Asigna 'BSTNodePrefab'.");
            return false;
        }

        DebugLog("✅ Configuración validada correctamente");
        return true;
    }

    /// <summary>
    /// Construye el árbol BST completo insertando los valores predefinidos.
    /// ALGORITMO BST:
    /// - El primer valor es la raíz
    /// - Valores menores van a la izquierda
    /// - Valores mayores van a la derecha
    /// </summary>
    private void BuildBSTTree()
    {
        DebugLog($"🏗️ Construyendo árbol BST con {predefinedValues.Length} valores...");

        // Recorrer todos los valores predefinidos
        for (int i = 0; i < predefinedValues.Length; i++)
        {
            int value = predefinedValues[i];
            
            // El primer valor es la raíz
            if (i == 0)
            {
                CreateRootNode(value);
            }
            else
            {
                // Los demás valores se insertan según reglas BST
                InsertNodeBST(value);
            }
        }

        DebugLog($"✅ Árbol construido con {allNodes.Count} nodos");
        PrintTreeStructure();
    }

    // ============================================================
    // FASE 2.1: MÉTODOS PÚBLICOS PARA EJERCICIOS
    // ============================================================

    /// <summary>
    /// FASE 2.1: Método público para insertar nodos en el árbol BST.
    /// Usado por Exercise01_Insertion y futuros ejercicios para construir el árbol.
    /// </summary>
    /// <param name="value">Valor del nodo a insertar</param>
    public void InsertNode(int value)
    {
        // El primer valor es la raíz
        if (rootNode == null)
        {
            CreateRootNode(value);
        }
        else
        {
            InsertNodeBST(value); // Método privado original
        }
    }

    /// <summary>
    /// FASE 2.1: Método público para calcular posiciones 3D de todos los nodos.
    /// Usado por Exercise01_Insertion después de construir el árbol.
    /// </summary>
    /// <param name="rootPosition">Posición de la raíz del árbol</param>
    public void CalculateAllNodePositions(Vector3 rootPosition)
    {
        treeRootPosition = rootPosition; // Actualizar posición raíz
        CalculateNodePositions(); // Método privado original
    }

    /// <summary>
    /// FASE 3: Calcula la posición 3D de un hijo basándose en la posición del padre.
    /// Usado por sistema de reorganización en cascada después de eliminación.
    /// </summary>
    /// <param name="parentPosition">Posición actual del nodo padre</param>
    /// <param name="childDepth">Profundidad del hijo en el árbol</param>
    /// <param name="isLeftChild">True si es hijo izquierdo, false si es derecho</param>
    /// <returns>Posición 3D calculada para el hijo</returns>
    public Vector3 CalculateChildPosition(Vector3 parentPosition, int childDepth, bool isLeftChild)
    {
        // Calcular offset horizontal basado en profundidad
        // Los nodos más profundos tienen menos separación horizontal
        float horizontalOffset = horizontalSpacing * Mathf.Pow(2, Mathf.Max(0, 3 - childDepth));
        
        // Dirección: izquierda (negativo) o derecha (positivo)
        float xOffset = isLeftChild ? -horizontalOffset : horizontalOffset;
        
        // Calcular posición local (antes de aplicar rotación)
        Vector3 localOffset = new Vector3(xOffset, -verticalSpacing, 0);
        
        // Aplicar rotación del árbol en el eje Y
        if (treeRotationY != 0f)
        {
            Quaternion rotation = Quaternion.Euler(0, treeRotationY, 0);
            localOffset = rotation * localOffset;
        }
        
        // Calcular nueva posición (padre + offset rotado)
        Vector3 childPosition = parentPosition + localOffset;
        
        DebugLog($"📍 Calculando posición hijo (izq: {isLeftChild}) de padre en {parentPosition}: {childPosition}");
        
        return childPosition;
    }

    /// <summary>
    /// FASE 2.1: Limpia el árbol completo (nodos, zonas, conexiones).
    /// Usado por ejercicios al reiniciar.
    /// </summary>
    public void ClearTree()
    {
        DebugLog("🧹 Limpiando árbol BST...");
        
        // Destruir GameObjects de nodos
        foreach (var node in allNodes)
        {
            if (node != null && node.gameObject != null)
            {
                Destroy(node.gameObject);
            }
        }
        
        allNodes.Clear();
        rootNode = null;
        nodesPlacedCount = 0;
        
        DebugLog("✅ Árbol limpiado");
    }

    /// <summary>
    /// FASE 2.1: Limpia todas las conexiones visuales (LineRenderers).
    /// Usado por ejercicios al reiniciar.
    /// </summary>
    public void ClearConnections()
    {
        DebugLog("🧹 Limpiando conexiones...");
        
        foreach (var connection in allConnections)
        {
            if (connection != null && connection.gameObject != null)
            {
                Destroy(connection.gameObject);
            }
        }
        
        allConnections.Clear();
        
        DebugLog("✅ Conexiones limpiadas");
    }

    /// <summary>
    /// Crea el nodo raíz del árbol (primer nodo).
    /// </summary>
    /// <param name="value">Valor del nodo raíz (50 para el MVP)</param>
    private void CreateRootNode(int value)
    {
        // Crear un GameObject vacío para el nodo raíz
        GameObject rootObject = new GameObject($"BSTNode_Root_{value}");
        rootObject.transform.SetParent(this.transform); // Organizarlo como hijo del Manager
        
        // Añadir el componente BSTNode
        rootNode = rootObject.AddComponent<BSTNode>();
        
        // Inicializar el nodo raíz
        rootNode.InitializeNode(value, 0, null); // depth=0, parent=null
        
        // Añadir a la lista de todos los nodos
        allNodes.Add(rootNode);
        
        DebugLog($"🌱 Nodo RAÍZ creado: {value}");
    }

    /// <summary>
    /// Inserta un nuevo nodo en el árbol siguiendo las reglas BST.
    /// ALGORITMO:
    /// 1. Empezar desde la raíz
    /// 2. Si el valor es menor, ir a la izquierda
    /// 3. Si el valor es mayor, ir a la derecha
    /// 4. Repetir hasta encontrar un espacio vacío
    /// </summary>
    /// <param name="value">Valor del nodo a insertar</param>
    private void InsertNodeBST(int value)
    {
        // Buscar la posición correcta en el árbol
        BSTNode parent = FindInsertPosition(rootNode, value, 0);
        
        if (parent == null)
        {
            Debug.LogError($"❌ Error al insertar nodo {value}: no se encontró posición");
            return;
        }

        // Crear el nuevo nodo
        GameObject nodeObject = new GameObject($"BSTNode_{value}");
        nodeObject.transform.SetParent(parent.transform); // Hijo del nodo padre
        
        BSTNode newNode = nodeObject.AddComponent<BSTNode>();
        newNode.InitializeNode(value, parent.treeDepth + 1, parent);
        
        // Asignar como hijo izquierdo o derecho según el valor
        if (value < parent.nodeValue)
        {
            parent.leftChild = newNode;
            newNode.SetAsLeftChild();
            DebugLog($"➕ Nodo {value} insertado como HIJO IZQUIERDO de {parent.nodeValue}");
        }
        else
        {
            parent.rightChild = newNode;
            newNode.SetAsRightChild();
            DebugLog($"➕ Nodo {value} insertado como HIJO DERECHO de {parent.nodeValue}");
        }
        
        allNodes.Add(newNode);
    }

    /// <summary>
    /// Encuentra la posición donde debe insertarse un nuevo nodo.
    /// Método recursivo que recorre el árbol.
    /// </summary>
    /// <param name="currentNode">Nodo actual que estamos evaluando</param>
    /// <param name="value">Valor que queremos insertar</param>
    /// <param name="depth">Profundidad actual (para evitar recursión infinita)</param>
    /// <returns>Nodo padre donde debe insertarse el nuevo nodo</returns>
    private BSTNode FindInsertPosition(BSTNode currentNode, int value, int depth)
    {
        // Seguridad: evitar recursión infinita
        if (depth > 10)
        {
            Debug.LogError("❌ Profundidad máxima alcanzada en BST");
            return null;
        }

        // Si el valor es menor, ir a la izquierda
        if (value < currentNode.nodeValue)
        {
            // Si no hay hijo izquierdo, esta es la posición
            if (currentNode.leftChild == null)
            {
                return currentNode;
            }
            // Si hay hijo izquierdo, continuar la búsqueda recursivamente
            return FindInsertPosition(currentNode.leftChild, value, depth + 1);
        }
        // Si el valor es mayor, ir a la derecha
        else
        {
            // Si no hay hijo derecho, esta es la posición
            if (currentNode.rightChild == null)
            {
                return currentNode;
            }
            // Si hay hijo derecho, continuar la búsqueda recursivamente
            return FindInsertPosition(currentNode.rightChild, value, depth + 1);
        }
    }

    // ============================================================
    // CÁLCULO DE POSICIONES 3D
    // ============================================================

    /// <summary>
    /// Calcula las posiciones 3D de todos los nodos en el espacio.
    /// MEJORA: Usa algoritmo IN-ORDER (como USFCA visualization) para distribución uniforme.
    /// </summary>
    private void CalculateNodePositions()
    {
        DebugLog("📐 Calculando posiciones 3D con algoritmo IN-ORDER...");

        // PASO 1: Asignar índices in-order a todos los nodos
        int inOrderIndex = 0;
        AssignInOrderIndices(rootNode, ref inOrderIndex);
        
        // PASO 2: Calcular el ancho total necesario
        int totalNodes = inOrderIndex; // Total de nodos en el árbol
        float totalWidth = totalNodes * baseConnectionDistance;
        
        // PASO 3: Calcular posiciones basadas en índice in-order y profundidad
        CalculateNodePositionsByInOrder(rootNode, totalWidth);
        
        DebugLog($"✅ Posiciones calculadas ({totalNodes} nodos, ancho total: {totalWidth:F2}m)");
    }

    /// <summary>
    /// Asigna índices in-order a cada nodo (recorrido izquierda-raíz-derecha).
    /// Este índice determina la posición horizontal del nodo.
    /// </summary>
    /// <param name="node">Nodo actual</param>
    /// <param name="currentIndex">Índice actual (se incrementa por referencia)</param>
    private void AssignInOrderIndices(BSTNode node, ref int currentIndex)
    {
        if (node == null) return;
        
        // 1. Procesar subárbol izquierdo primero
        AssignInOrderIndices(node.leftChild, ref currentIndex);
        
        // 2. Asignar índice al nodo actual
        node.gameObject.name = $"BSTNode_{node.nodeValue}_InOrder{currentIndex}";
        currentIndex++;
        
        // 3. Procesar subárbol derecho
        AssignInOrderIndices(node.rightChild, ref currentIndex);
    }

    /// <summary>
    /// Calcula posiciones finales basadas en índice in-order y profundidad.
    /// HORIZONTAL: Basado en índice in-order (distribución uniforme)
    /// VERTICAL: Basado en profundidad del nodo
    /// </summary>
    /// <param name="node">Nodo actual</param>
    /// <param name="totalWidth">Ancho total del árbol</param>
    private void CalculateNodePositionsByInOrder(BSTNode node, float totalWidth)
    {
        if (node == null) return;
        
        // Extraer índice in-order del nombre del GameObject
        string nodeName = node.gameObject.name;
        int inOrderIndex = ExtractInOrderIndex(nodeName);
        
        // Calcular posición horizontal basada en índice in-order
        // Centrar el árbol: restar la mitad del ancho total
        float horizontalPosition = (inOrderIndex * baseConnectionDistance) - (totalWidth / 2f);
        
        // Calcular posición vertical basada en profundidad
        float verticalPosition = treeRootPosition.y - (node.treeDepth * baseConnectionDistance);
        
        // Calcular posición local (antes de aplicar rotación)
        Vector3 localPosition = new Vector3(
            horizontalPosition,
            verticalPosition - treeRootPosition.y,  // Relativo a la raíz
            0f
        );
        
        // Aplicar rotación del árbol en el eje Y
        if (treeRotationY != 0f)
        {
            Quaternion rotation = Quaternion.Euler(0, treeRotationY, 0);
            localPosition = rotation * localPosition;
        }
        
        // Asignar posición final (local + raíz)
        node.targetPosition = treeRootPosition + localPosition;
        
        DebugLog($"📍 Nodo {node.nodeValue} (in-order: {inOrderIndex}, depth: {node.treeDepth}) " +
                 $"→ posición: {node.targetPosition}");
        
        // Procesar hijos recursivamente
        CalculateNodePositionsByInOrder(node.leftChild, totalWidth);
        CalculateNodePositionsByInOrder(node.rightChild, totalWidth);
    }

    /// <summary>
    /// Extrae el índice in-order del nombre del GameObject.
    /// Formato esperado: "BSTNode_50_InOrder3"
    /// </summary>
    /// <param name="nodeName">Nombre del GameObject</param>
    /// <returns>Índice in-order</returns>
    private int ExtractInOrderIndex(string nodeName)
    {
        string[] parts = nodeName.Split('_');
        if (parts.Length >= 3)
        {
            string inOrderPart = parts[2]; // "InOrder3"
            string indexString = inOrderPart.Replace("InOrder", "");
            if (int.TryParse(indexString, out int index))
            {
                return index;
            }
        }
        
        Debug.LogWarning($"⚠️ No se pudo extraer índice in-order de: {nodeName}");
        return 0;
    }

    /// <summary>
    /// OBSOLETO: Método antiguo de cálculo recursivo.
    /// Mantenido por compatibilidad, pero ya no se usa.
    /// </summary>
    private void CalculateNodePositionRecursive(BSTNode node, Vector3 parentPosition, float horizontalOffset)
    {
        if (node == null) return;

        // Calcular posición del hijo izquierdo
        if (node.leftChild != null)
        {
            Vector3 leftPosition = parentPosition + new Vector3(-horizontalOffset, -verticalSpacing, 0);
            node.leftChild.targetPosition = leftPosition;
            
            DebugLog($"📍 Nodo {node.leftChild.nodeValue} posición: {leftPosition}");
            
            // Recursión con offset reducido (los nodos más profundos están más juntos)
            CalculateNodePositionRecursive(node.leftChild, leftPosition, horizontalOffset / 2f);
        }

        // Calcular posición del hijo derecho
        if (node.rightChild != null)
        {
            Vector3 rightPosition = parentPosition + new Vector3(horizontalOffset, -verticalSpacing, 0);
            node.rightChild.targetPosition = rightPosition;
            
            DebugLog($"📍 Nodo {node.rightChild.nodeValue} posición: {rightPosition}");
            
            // Recursión con offset reducido
            CalculateNodePositionRecursive(node.rightChild, rightPosition, horizontalOffset / 2f);
        }
    }

    // ============================================================
    // MEJORA 3: SISTEMA DE ESPACIADO DINÁMICO (OBSOLETO - Ahora usa IN-ORDER)
    // ============================================================

    /// <summary>
    /// OBSOLETO: El algoritmo IN-ORDER no necesita calcular maxDepth.
    /// Mantenido por compatibilidad.
    /// </summary>
    /// <returns>Profundidad máxima del árbol</returns>
    private int CalculateMaxDepth()
    {
        int maxDepth = 0;
        foreach (BSTNode node in allNodes)
        {
            if (node.isPlaced && node.treeDepth > maxDepth)
            {
                maxDepth = node.treeDepth;
            }
        }
        return maxDepth;
    }

    /// <summary>
    /// OBSOLETO: El algoritmo IN-ORDER no usa distancia/ángulo por niveles.
    /// Mantenido por compatibilidad.
    /// </summary>
    /// <param name="nodeDepth">Profundidad del nodo padre</param>
    /// <param name="maxDepth">Profundidad máxima actual del árbol</param>
    /// <returns>Tupla con (distance, angle)</returns>
    private (float distance, float angle) CalculateConnectionParameters(int nodeDepth, int maxDepth)
    {
        // SOLUCIÓN: Usar escala LOGARÍTMICA en lugar de EXPONENCIAL
        // Problema anterior: × 2^n crece demasiado rápido (8x, 16x, 32x...)
        // Solución nueva: Crecimiento suave usando logaritmo
        
        // Calcular cuántos niveles faltan hasta el máximo
        int levelsFromMax = maxDepth - nodeDepth;
        if (levelsFromMax < 0) levelsFromMax = 0;
        
        // DISTANCIA: Crecimiento logarítmico suave
        // Formula: baseDistance × (1 + log₂(levelsFromMax + 1))
        // 
        // Ejemplos con baseDistance = 0.65m:
        // levelsFromMax = 0: 0.65m × (1 + log₂(1)) = 0.65m × 1.0 = 0.65m
        // levelsFromMax = 1: 0.65m × (1 + log₂(2)) = 0.65m × 2.0 = 1.30m
        // levelsFromMax = 2: 0.65m × (1 + log₂(3)) = 0.65m × 2.58 = 1.68m
        // levelsFromMax = 3: 0.65m × (1 + log₂(4)) = 0.65m × 3.0 = 1.95m
        // levelsFromMax = 4: 0.65m × (1 + log₂(5)) = 0.65m × 3.32 = 2.16m
        //
        // RESULTADO: Crece gradualmente sin volverse excesivo
        
        float distanceMultiplier = 1f + Mathf.Log(levelsFromMax + 1, 2);
        float distance = baseConnectionDistance * distanceMultiplier;
        
        // ÁNGULO: División más suave usando raíz cuadrada en lugar de exponencial
        // Formula: baseAngle / sqrt(levelsFromMax + 1)
        //
        // Ejemplos con baseAngle = 30°:
        // levelsFromMax = 0: 30° / sqrt(1) = 30.0°
        // levelsFromMax = 1: 30° / sqrt(2) = 21.2°
        // levelsFromMax = 2: 30° / sqrt(3) = 17.3°
        // levelsFromMax = 3: 30° / sqrt(4) = 15.0°
        // levelsFromMax = 4: 30° / sqrt(5) = 13.4°
        //
        // RESULTADO: Ángulos decrecen gradualmente, manteniéndose visibles
        
        float angleDivisor = Mathf.Sqrt(levelsFromMax + 1);
        float angle = baseConnectionAngle / angleDivisor;
        
        // Aplicar límite mínimo al ángulo
        if (angle < minimumAngle)
        {
            angle = minimumAngle;
            DebugLog($"⚠️ Ángulo limitado a mínimo: {minimumAngle}°");
        }
        
        DebugLog($"🔢 Nivel {nodeDepth} → {nodeDepth + 1} (faltan {levelsFromMax} hasta max {maxDepth}): " +
                 $"distancia={distance:F3}m (base × {distanceMultiplier:F2}), " +
                 $"ángulo={angle:F2}° (base ÷ {angleDivisor:F2})");
        
        return (distance, angle);
    }

    /// <summary>
    /// MEJORA: Recalcula TODAS las posiciones usando algoritmo IN-ORDER.
    /// Se llama cuando se detecta un nuevo nivel o se coloca un nodo.
    /// </summary>
    private void RecalculateAllNodePositions()
    {
        DebugLog("🔄 Recalculando TODAS las posiciones con algoritmo IN-ORDER...");

        // Simplemente llamar al método principal de cálculo
        // que ya implementa el algoritmo in-order correcto
        CalculateNodePositions();
    }

    /// <summary>
    /// OBSOLETO: Método antiguo de recálculo recursivo.
    /// Ahora se usa el algoritmo in-order para todo.
    /// </summary>
    private void RecalculateNodePositionRecursive(BSTNode node, Vector3 parentPosition, int maxDepth)
    {
        if (node == null) return;

        // Obtener parámetros dinámicos para este nivel
        var (distance, angle) = CalculateConnectionParameters(node.treeDepth, maxDepth);

        // Convertir ángulo a radianes
        float angleRad = angle * Mathf.Deg2Rad;

        // Calcular offset usando trigonometría
        // X = distancia * cos(ángulo)  →  componente horizontal
        // Y = -distancia * sin(ángulo) →  componente vertical (negativo = hacia abajo)
        float horizontalOffset = distance * Mathf.Cos(angleRad);
        float verticalOffset = -distance * Mathf.Sin(angleRad);

        // Calcular posición del hijo izquierdo
        if (node.leftChild != null)
        {
            // Izquierda: offset negativo en X
            Vector3 leftPosition = parentPosition + new Vector3(-horizontalOffset, verticalOffset, 0);
            node.leftChild.targetPosition = leftPosition;
            
            DebugLog($"📍 Nodo {node.leftChild.nodeValue} (izq de {node.nodeValue}): " +
                     $"pos={leftPosition}, dist={distance:F2}m, ángulo={angle:F1}°");
            
            // Recursión para hijos del hijo izquierdo
            RecalculateNodePositionRecursive(node.leftChild, leftPosition, maxDepth);
        }

        // Calcular posición del hijo derecho
        if (node.rightChild != null)
        {
            // Derecha: offset positivo en X
            Vector3 rightPosition = parentPosition + new Vector3(horizontalOffset, verticalOffset, 0);
            node.rightChild.targetPosition = rightPosition;
            
            DebugLog($"📍 Nodo {node.rightChild.nodeValue} (der de {node.nodeValue}): " +
                     $"pos={rightPosition}, dist={distance:F2}m, ángulo={angle:F1}°");
            
            // Recursión para hijos del hijo derecho
            RecalculateNodePositionRecursive(node.rightChild, rightPosition, maxDepth);
        }
    }

    /// <summary>
    /// MEJORA 3: Actualiza las conexiones, nodos visuales y PlacementZones cuando se agrega un nuevo nivel.
    /// </summary>
    /// <param name="newMaxDepth">Nueva profundidad máxima del árbol</param>
    private void UpdateTreeLayoutForNewLevel(int newMaxDepth)
    {
        DebugLog($"🆕 MEJORA 3: Actualizando layout del árbol para nivel {newMaxDepth}");

        // PASO 1: Recalcular todas las posiciones de nodos
        RecalculateAllNodePositions();

        // PASO 2: Mover nodos visuales ya colocados a sus nuevas posiciones
        int movedNodes = 0;
        foreach (BSTNode node in allNodes)
        {
            if (node.isPlaced && node.visualTransform != null)
            {
                node.visualTransform.position = node.targetPosition;
                movedNodes++;
            }
        }
        DebugLog($"   ✅ {movedNodes} nodos visuales actualizados");

        // PASO 3: Actualizar todas las conexiones (LineRenderers)
        int updatedConnections = 0;
        foreach (NodeConnectionRenderer connection in allConnections)
        {
            if (connection != null)
            {
                connection.UpdateConnectionPositions();
                updatedConnections++;
            }
        }
        DebugLog($"   ✅ {updatedConnections} conexiones actualizadas");

        // PASO 4: Actualizar PlacementZones (normales e hipotéticas)
        int updatedZones = 0;
        int updatedHypotheticalZones = 0;
        
        foreach (PlacementZone zone in allPlacementZones)
        {
            if (zone == null) continue;

            // MEJORA 3 FIX: Actualizar zonas normales (con nodo asociado)
            if (zone.associatedNode != null)
            {
                zone.transform.position = zone.associatedNode.targetPosition;
                updatedZones++;
            }
            // MEJORA 3 FIX: Actualizar zonas hipotéticas (sin nodo, pero con padre)
            else if (zone.IsHypotheticalZone() && zone.GetParentNodeForValidation() != null)
            {
                BSTNode parentNode = zone.GetParentNodeForValidation();
                bool isLeft = zone.IsLeftChildZone();
                
                // Calcular posición hipotética usando sistema dinámico
                Vector3 hypotheticalPosition = CalculateHypotheticalChildPosition(parentNode, isLeft, newMaxDepth);
                zone.transform.position = hypotheticalPosition;
                
                updatedHypotheticalZones++;
                DebugLog($"   🔄 Zona hipotética actualizada: {zone.gameObject.name} → {hypotheticalPosition}");
            }
        }
        
        DebugLog($"   ✅ {updatedZones} PlacementZones normales actualizadas");
        DebugLog($"   ✅ {updatedHypotheticalZones} PlacementZones hipotéticas actualizadas");

        DebugLog($"🎉 MEJORA 3: Layout actualizado completamente para nivel {newMaxDepth}");
    }

    /// <summary>
    /// MEJORA 3 FIX: Calcula la posición donde debería estar un hijo hipotético.
    /// Usa el mismo sistema dinámico de conexiones (distancia + ángulo).
    /// </summary>
    /// <param name="parentNode">Nodo padre</param>
    /// <param name="isLeftChild">True si es hijo izquierdo, False si derecho</param>
    /// <param name="maxDepth">Profundidad máxima actual del árbol</param>
    /// <returns>Posición 3D calculada</returns>
    /// <summary>
    /// MEJORA 5 FIX: Calcula posición hipotética usando IN-ORDER spacing algorithm.
    /// Predice dónde estaría un nodo hijo si se agregara al árbol.
    /// </summary>
    private Vector3 CalculateHypotheticalChildPosition(BSTNode parentNode, bool isLeftChild, int maxDepth)
    {
        // ESTRATEGIA: Simular cómo se vería el árbol si agregáramos este hijo hipotético
        // y calcular su posición usando el mismo algoritmo IN-ORDER que los nodos reales
        
        // PASO 1: Contar cuántos nodos existirían a la IZQUIERDA de este hijo hipotético
        int nodesOnLeft = CountNodesInRange(rootNode, int.MinValue, GetHypotheticalValue(parentNode, isLeftChild));
        
        // PASO 2: El índice in-order de este hijo hipotético sería igual al número de nodos a su izquierda
        int hypotheticalInOrderIndex = nodesOnLeft;
        
        // PASO 3: Calcular total de nodos incluyendo el hipotético
        int totalNodesWithHypothetical = allNodes.Count + 1;
        float totalWidth = totalNodesWithHypothetical * baseConnectionDistance;
        
        // PASO 4: Calcular posición horizontal basada en índice in-order
        float horizontalPosition = (hypotheticalInOrderIndex * baseConnectionDistance) - (totalWidth / 2f);
        
        // PASO 5: Calcular posición vertical basada en profundidad
        int childDepth = parentNode.treeDepth + 1;
        float verticalPosition = treeRootPosition.y - (childDepth * baseConnectionDistance);
        
        // PASO 6: Calcular posición local (antes de aplicar rotación)
        Vector3 localPosition = new Vector3(
            horizontalPosition,
            verticalPosition - treeRootPosition.y,  // Relativo a la raíz
            0f
        );
        
        // PASO 7: Aplicar rotación del árbol en el eje Y
        if (treeRotationY != 0f)
        {
            Quaternion rotation = Quaternion.Euler(0, treeRotationY, 0);
            localPosition = rotation * localPosition;
        }
        
        // PASO 8: Posición final (local + raíz)
        Vector3 hypotheticalPosition = treeRootPosition + localPosition;
        
        DebugLog($"🔮 Hijo hipotético {(isLeftChild ? "IZQ" : "DER")} de {parentNode.nodeValue}: " +
                 $"valor={GetHypotheticalValue(parentNode, isLeftChild)}, inOrder={hypotheticalInOrderIndex}, pos={hypotheticalPosition}");
        
        return hypotheticalPosition;
    }
    
    /// <summary>
    /// MEJORA 5 FIX: Determina qué valor tendría un hijo hipotético basado en reglas BST.
    /// Esto es necesario para calcular su índice in-order correcto.
    /// </summary>
    private int GetHypotheticalValue(BSTNode parentNode, bool isLeftChild)
    {
        // El valor real del hijo hipotético lo decide el jugador, pero para posicionamiento
        // necesitamos un valor de referencia que respete las reglas BST:
        // - Hijo izquierdo: menor que padre
        // - Hijo derecho: mayor que padre
        
        if (isLeftChild)
        {
            // Buscar el mayor valor que puede tener (menor que padre)
            // En la práctica, podría ser cualquier valor < parentNode.nodeValue
            // Usamos (parentNode.nodeValue - 1) como referencia
            return parentNode.nodeValue - 1;
        }
        else
        {
            // Buscar el menor valor que puede tener (mayor que padre)
            // En la práctica, podría ser cualquier valor > parentNode.nodeValue
            // Usamos (parentNode.nodeValue + 1) como referencia
            return parentNode.nodeValue + 1;
        }
    }
    
    /// <summary>
    /// MEJORA 5 FIX: Cuenta cuántos nodos del árbol tienen valores en un rango específico.
    /// Usado para determinar el índice in-order de un nodo hipotético.
    /// </summary>
    private int CountNodesInRange(BSTNode node, int minValue, int maxValue)
    {
        if (node == null) return 0;
        
        int count = 0;
        
        // Si el nodo actual está en el rango, contarlo
        if (node.nodeValue >= minValue && node.nodeValue < maxValue)
        {
            count = 1;
        }
        
        // Recursión en subárbol izquierdo (todos los valores menores)
        count += CountNodesInRange(node.leftChild, minValue, maxValue);
        
        // Recursión en subárbol derecho (todos los valores mayores)
        count += CountNodesInRange(node.rightChild, minValue, maxValue);
        
        return count;
    }

    // ============================================================
    // CREACIÓN DE PLACEMENT ZONES (FASE 3)
    // ============================================================

    /// <summary>
    /// Crea PlacementZones en todas las posiciones donde deben colocarse los nodos.
    /// FASE 3: Cada nodo tendrá una zona de colocación visible para el jugador.
    /// </summary>
    // ============================================================
    // CREACIÓN DE PLACEMENTZONES (FASE 5 - DINÁMICAS)
    // ============================================================

    /// <summary>
    /// FASE 5: Crea solo la PlacementZone inicial (la de la raíz del árbol).
    /// Las demás zonas se crearán dinámicamente cuando se coloque cada nodo.
    /// </summary>
    private void CreateInitialPlacementZone()
    {
        DebugLog("🎯 FASE 5: Creando PlacementZone inicial (solo raíz)...");

        // Crear un GameObject padre para organizar las zones
        GameObject zonesParent = GameObject.Find("PlacementZones");
        if (zonesParent == null)
        {
            zonesParent = new GameObject("PlacementZones");
            zonesParent.transform.SetParent(this.transform);
        }

        // Crear zona solo para el nodo raíz
        if (rootNode != null)
        {
            CreatePlacementZoneForNode(rootNode, zonesParent.transform);
            DebugLog($"✅ PlacementZone inicial creada para raíz (nodo {rootNode.nodeValue})");
        }
        else
        {
            Debug.LogError("❌ No se puede crear PlacementZone inicial: rootNode es null");
        }
    }

    /// <summary>
    /// FASE 5: Crea una PlacementZone para un nodo específico.
    /// Este método se usa tanto para la raíz como para crear zonas dinámicamente.
    /// </summary>
    /// <param name="node">Nodo para el cual crear la zona</param>
    /// <param name="parent">Transform padre donde crear la zona (opcional)</param>
    private void CreatePlacementZoneForNode(BSTNode node, Transform parent = null)
    {
        if (node == null)
        {
            Debug.LogWarning("⚠️ Intento de crear PlacementZone para nodo null");
            return;
        }

        // Crear GameObject para la zona
        GameObject zoneObject = new GameObject($"PlacementZone_{node.nodeValue}");
        
        // Asignar padre si se especificó, sino buscar el padre estándar
        if (parent != null)
        {
            zoneObject.transform.SetParent(parent);
        }
        else
        {
            GameObject zonesParent = GameObject.Find("PlacementZones");
            if (zonesParent != null)
            {
                zoneObject.transform.SetParent(zonesParent.transform);
            }
        }

        zoneObject.transform.position = node.targetPosition;

        // Añadir componente PlacementZone
        PlacementZone zone = zoneObject.AddComponent<PlacementZone>();
        
        // CONFIGURACIÓN GLOBAL: Aplicar escala y radio de detección
        zoneObject.transform.localScale = globalPlacementZoneScale;
        zone.detectionRadius = globalDetectionRadius;
        
        // Inicializar la zona con el nodo asociado
        zone.Initialize(node);

        // Añadir a la lista
        allPlacementZones.Add(zone);

        DebugLog($"   ✅ PlacementZone creada para nodo {node.nodeValue} en {node.targetPosition}");
    }

    /// <summary>
    /// FASE 5: Crea PlacementZones para los hijos de un nodo (izquierdo y derecho).
    /// Se llama cuando un nodo padre es colocado correctamente.
    /// 
    /// MODIFICACIÓN PEDAGÓGICA: Ahora crea AMBAS zonas (izquierda y derecha) aunque
    /// el hijo no exista en la lista de valores, para que el usuario deba pensar
    /// en la regla BST en lugar de solo colocar el nodo en la única zona visible.
    /// 
    /// FASE 2.1: Ahora es PUBLIC para que Exercise pueda llamarlo.
    /// </summary>
    /// <param name="parentNode">Nodo padre cuyos hijos necesitan zonas</param>
    public void CreatePlacementZonesForChildren(BSTNode parentNode)
    {
        if (parentNode == null) return;

        DebugLog($"🎯 FASE 5: Creando PlacementZones para hijos de nodo {parentNode.nodeValue}");

        int zonesCreated = 0;
        
        // MEJORA 3: Usar sistema dinámico para calcular posiciones
        int currentMaxDepth = CalculateMaxDepth();
        
        // ZONA IZQUIERDA: Siempre crear, sin importar si existe el hijo
        Vector3 leftPosition = CalculateHypotheticalChildPosition(parentNode, true, currentMaxDepth);
        CreatePlacementZoneAtPosition(leftPosition, parentNode, true); // true = es hijo izquierdo
        zonesCreated++;
        
        if (parentNode.leftChild != null)
        {
            DebugLog($"   ➡️ Zona IZQUIERDA creada en {leftPosition} (hijo real: {parentNode.leftChild.nodeValue})");
        }
        else
        {
            DebugLog($"   ➡️ Zona IZQUIERDA creada en {leftPosition} (hijo hipotético)");
        }

        // ZONA DERECHA: Siempre crear, sin importar si existe el hijo
        Vector3 rightPosition = CalculateHypotheticalChildPosition(parentNode, false, currentMaxDepth);
        CreatePlacementZoneAtPosition(rightPosition, parentNode, false); // false = es hijo derecho
        zonesCreated++;
        
        if (parentNode.rightChild != null)
        {
            DebugLog($"   ➡️ Zona DERECHA creada en {rightPosition} (hijo real: {parentNode.rightChild.nodeValue})");
        }
        else
        {
            DebugLog($"   ➡️ Zona DERECHA creada en {rightPosition} (hijo hipotético)");
        }

        DebugLog($"✅ {zonesCreated} PlacementZone(s) creada(s) para hijos de {parentNode.nodeValue}");
    }

    /// <summary>
    /// FASE 5 (NUEVO): Crea una PlacementZone en una posición específica.
    /// Esta zona estará asociada al nodo hijo real (si existe) o será una zona "hipotética"
    /// que validará correctamente según las reglas BST.
    /// </summary>
    /// <param name="position">Posición donde crear la zona</param>
    /// <param name="parentNode">Nodo padre (para validación)</param>
    /// <param name="isLeftChild">True si es zona de hijo izquierdo, False si es derecho</param>
    private void CreatePlacementZoneAtPosition(Vector3 position, BSTNode parentNode, bool isLeftChild)
    {
        // Determinar el nodo hijo asociado (puede ser null si no existe en la lista)
        BSTNode childNode = isLeftChild ? parentNode.leftChild : parentNode.rightChild;

        // Crear GameObject para la zona
        string zoneName = childNode != null 
            ? $"PlacementZone_{childNode.nodeValue}" 
            : $"PlacementZone_Hypothetical_{parentNode.nodeValue}_{(isLeftChild ? "L" : "R")}";
        
        GameObject zoneObject = new GameObject(zoneName);
        
        // Buscar el padre estándar
        GameObject zonesParent = GameObject.Find("PlacementZones");
        if (zonesParent != null)
        {
            zoneObject.transform.SetParent(zonesParent.transform);
        }

        zoneObject.transform.position = position;

        // Añadir componente PlacementZone
        PlacementZone zone = zoneObject.AddComponent<PlacementZone>();
        
        // CONFIGURACIÓN GLOBAL: Aplicar escala y radio de detección
        zoneObject.transform.localScale = globalPlacementZoneScale;
        zone.detectionRadius = globalDetectionRadius;
        
        // Inicializar la zona
        if (childNode != null)
        {
            // Zona con nodo real: inicializar normalmente
            zone.Initialize(childNode);
        }
        else
        {
            // Zona hipotética: necesitamos crear un método especial de inicialización
            // que acepte el padre y la dirección para validar correctamente
            zone.InitializeHypothetical(parentNode, isLeftChild);
        }

        // Añadir a la lista
        allPlacementZones.Add(zone);

        DebugLog($"   ✅ PlacementZone creada en {position}");
    }

    /// <summary>
    /// MEJORA 1: Destruye las PlacementZones hipotéticas del nodo padre.
    /// Se llama cuando un nodo hijo es colocado correctamente.
    /// </summary>
    /// <param name="childNode">Nodo hijo que acaba de colocarse</param>
    private void DestroyHypotheticalZonesOfParent(BSTNode childNode)
    {
        // Si el nodo no tiene padre (es raíz), no hay nada que hacer
        if (childNode.parentNode == null) return;

        BSTNode parentNode = childNode.parentNode;
        
        // Determinar qué tipo de hijo es (izquierdo o derecho)
        bool isLeftChild = (parentNode.leftChild == childNode);
        bool isRightChild = (parentNode.rightChild == childNode);

        DebugLog($"🧹 MEJORA 1 FIX: Limpiando SOLO la zona hipotética específica del padre {parentNode.nodeValue}");
        DebugLog($"   Nodo hijo colocado: {childNode.nodeValue} ({(isLeftChild ? "IZQUIERDA" : "DERECHA")})");

        // Buscar y destruir SOLO la zona hipotética donde se colocó el hijo
        List<PlacementZone> zonesToRemove = new List<PlacementZone>();

        foreach (PlacementZone zone in allPlacementZones)
        {
            // Verificar si es zona hipotética del padre
            if (zone.IsHypotheticalZone() && zone.GetParentNodeForValidation() == parentNode)
            {
                // CRÍTICO: Solo destruir la zona que corresponde al hijo que acabamos de colocar
                bool zoneIsLeftChild = zone.IsLeftChildZone();
                
                // Si el hijo colocado es izquierdo, destruir solo la zona izquierda
                // Si el hijo colocado es derecho, destruir solo la zona derecha
                if ((isLeftChild && zoneIsLeftChild) || (isRightChild && !zoneIsLeftChild))
                {
                    zonesToRemove.Add(zone);
                    string sideName = zoneIsLeftChild ? "IZQUIERDA" : "DERECHA";
                    DebugLog($"   🗑️ Destruyendo zona hipotética {sideName}: {zone.gameObject.name}");
                }
                else
                {
                    // La zona del hermano (sibling) debe permanecer
                    string sideName = zoneIsLeftChild ? "IZQUIERDA" : "DERECHA";
                    DebugLog($"   ✅ Manteniendo zona hipotética {sideName}: {zone.gameObject.name} (hermano no colocado aún)");
                }
            }
        }

        // Destruir las zonas encontradas
        foreach (PlacementZone zone in zonesToRemove)
        {
            allPlacementZones.Remove(zone);
            Destroy(zone.gameObject);
        }

        if (zonesToRemove.Count > 0)
        {
            DebugLog($"✅ {zonesToRemove.Count} zona(s) hipotética(s) destruida(s) del padre {parentNode.nodeValue}");
        }
        else
        {
            DebugLog($"⚠️ No se encontraron zonas hipotéticas para destruir (esto puede ser normal)");
        }
    }

    /// <summary>
    /// MEJORA 1 (VERSIÓN FINAL): Destruye TODAS las PlacementZones hipotéticas restantes
    /// una vez que se han colocado todos los nodos del ejercicio.
    /// FASE 2.1: Ahora es PUBLIC para que Exercise pueda llamarlo al finalizar.
    /// </summary>
    public void DestroyAllHypotheticalZones()
    {
        DebugLog($"🧹 MEJORA 1: Limpiando TODAS las zonas hipotéticas restantes");

        // Buscar todas las zonas hipotéticas
        List<PlacementZone> zonesToRemove = new List<PlacementZone>();

        foreach (PlacementZone zone in allPlacementZones)
        {
            // Verificar si es zona hipotética
            if (zone != null && zone.IsHypotheticalZone())
            {
                zonesToRemove.Add(zone);
                DebugLog($"   🗑️ Marcando para destruir zona hipotética: {zone.gameObject.name}");
            }
        }

        // Destruir las zonas encontradas
        foreach (PlacementZone zone in zonesToRemove)
        {
            if (zone != null)
            {
                allPlacementZones.Remove(zone);
                Destroy(zone.gameObject);
            }
        }

        if (zonesToRemove.Count > 0)
        {
            DebugLog($"✅ MEJORA 1 COMPLETADA: {zonesToRemove.Count} zona(s) hipotética(s) destruida(s)");
        }
        else
        {
            DebugLog($"ℹ️ No hay zonas hipotéticas para destruir");
        }
    }

    /// <summary>
    /// FASE 3 (ORIGINAL - OBSOLETO): Crea PlacementZones para TODOS los nodos.
    /// NOTA: Este método ya NO se usa en FASE 5, lo dejamos comentado por si necesitas revertir.
    /// </summary>
    /*
    private void CreatePlacementZones()
    {
        DebugLog("🎯 Creando PlacementZones...");

        // Crear un GameObject padre para organizar las zones
        GameObject zonesParent = new GameObject("PlacementZones");
        zonesParent.transform.SetParent(this.transform);

        // Crear una zona para cada nodo
        foreach (BSTNode node in allNodes)
        {
            // Crear GameObject para la zona
            GameObject zoneObject = new GameObject($"PlacementZone_{node.nodeValue}");
            zoneObject.transform.SetParent(zonesParent.transform);
            zoneObject.transform.position = node.targetPosition;

            // Añadir componente PlacementZone
            PlacementZone zone = zoneObject.AddComponent<PlacementZone>();
            
            // Inicializar la zona con el nodo asociado
            zone.Initialize(node);

            // Añadir a la lista
            allPlacementZones.Add(zone);

            DebugLog($"   ✅ PlacementZone creada para nodo {node.nodeValue} en {node.targetPosition}");
        }

        DebugLog($"✅ {allPlacementZones.Count} PlacementZones creadas exitosamente");
    }
    */

    // ============================================================
    // GESTIÓN DE SPAWN (FASE 4)
    // ============================================================

    /// <summary>
    /// Prepara la cola de nodos que deben spawnearse.
    /// FASE 4: Ahora instancia el primer nodo automáticamente.
    /// </summary>
    private void PrepareSpawnQueue()
    {
        DebugLog("📦 Preparando cola de spawn...");

        // Añadir todos los nodos a la cola en el orden de inserción
        foreach (BSTNode node in allNodes)
        {
            nodesToSpawn.Enqueue(node);
            DebugLog($"   → Nodo {node.nodeValue} añadido a la cola");
        }

        DebugLog($"✅ Cola de spawn lista con {nodesToSpawn.Count} nodos");
        
        // FASE 4: Spawnear el primer nodo automáticamente
        SpawnNextNode();
    }

    /// <summary>
    /// Instancia el siguiente nodo de la cola en el punto de spawn.
    /// FASE 4: Crea el prefab, lo vincula con el nodo lógico, y lo posiciona.
    /// </summary>
    private void SpawnNextNode()
    {
        // Verificar que hay nodos pendientes
        if (nodesToSpawn.Count == 0)
        {
            DebugLog("✅ ¡Todos los nodos han sido spawneados!");
            return;
        }

        // Verificar que el prefab está asignado
        if (nodePrefab == null)
        {
            Debug.LogError("❌ No se puede spawnear: nodePrefab no está asignado en el Inspector");
            return;
        }

        // Sacar el siguiente nodo de la cola
        BSTNode nextNode = nodesToSpawn.Dequeue();
        currentSpawnedNode = nextNode;

        DebugLog($"🎯 Spawneando nodo con valor: {nextNode.nodeValue}");

        // Obtener posición de spawn
        Vector3 spawnPosition = GetSpawnPosition();

        // Calcular rotación del nodo (aplicar nodeRotationY)
        Quaternion nodeRotation = Quaternion.Euler(0f, nodeRotationY, 0f);

        // Instanciar el prefab con la rotación especificada
        GameObject nodeInstance = Instantiate(nodePrefab, spawnPosition, nodeRotation);
        nodeInstance.name = $"BSTNodeVisual_{nextNode.nodeValue}";

        // Obtener componentes del prefab instanciado
        BSTNodeVisual visualComponent = nodeInstance.GetComponent<BSTNodeVisual>();
        
        if (visualComponent == null)
        {
            Debug.LogError($"❌ El prefab {nodePrefab.name} no tiene el componente BSTNodeVisual");
            Destroy(nodeInstance);
            return;
        }

        // CRÍTICO: Vincular el componente visual con el nodo lógico
        visualComponent.Initialize(nextNode);

        DebugLog($"✅ Nodo {nextNode.nodeValue} spawneado correctamente en {spawnPosition}");
        DebugLog($"📊 Nodos restantes en cola: {nodesToSpawn.Count}");
    }

    /// <summary>
    /// Callback público que se llama cuando un nodo es colocado correctamente.
    /// FASE 4: Spawnea el siguiente nodo cuando el actual se coloca bien.
    /// FASE 7: Crea conexiones visuales (LineRenderers) con el padre.
    /// FASE 2.1: En modo Exercise, solo maneja conexiones. El Exercise maneja zonas.
    /// </summary>
    /// <param name="placedNode">El nodo que fue colocado correctamente</param>
    public void OnNodePlacedCorrectly(BSTNode placedNode)
    {
        DebugLog($"🎉 ¡Nodo {placedNode.nodeValue} colocado correctamente!");

        // Marcar el nodo como colocado
        placedNode.MarkAsPlaced();
        
        // FASE 2.1: Detectar si hay un Exercise en la escena
        ExerciseBase exercise = FindObjectOfType<ExerciseBase>();
        
        if (exercise != null)
        {
            // Modo Exercise: SOLO crear conexión visual, no incrementar contador ni crear zonas
            // El Exercise maneja eso
            DebugLog("ℹ️ Modo Exercise detectado - delegando lógica al Exercise");
            
            // FASE 7: Crear conexión visual con el padre si existe
            CreateConnectionToParent(placedNode);
            
            // MEJORA 1: Destruir zonas hipotéticas del padre (si las tiene)
            DestroyHypotheticalZonesOfParent(placedNode);
            
            // NO crear zonas aquí, el Exercise lo hace
            // NO incrementar contador, el Exercise lo hace
            // NO spawnear siguiente nodo, el Exercise lo hace
            return;
        }
        
        // Modo automático (backward compatibility): hacer todo como antes
        nodesPlacedCount++;

        // MEJORA 3: Detectar si se agregó un nuevo nivel al árbol
        int currentMaxDepth = CalculateMaxDepth();
        bool newLevelAdded = (currentMaxDepth > previousMaxDepth);

        if (newLevelAdded)
        {
            DebugLog($"🆕 MEJORA 3: Nuevo nivel detectado! Anterior: {previousMaxDepth}, Actual: {currentMaxDepth}");
        }

        // MEJORA 5 FIX: Si se agregó un nuevo nivel, actualizar PRIMERO todo el layout
        // ANTES de crear conexiones y zonas, para que usen posiciones correctas
        if (newLevelAdded)
        {
            UpdateTreeLayoutForNewLevel(currentMaxDepth);
            previousMaxDepth = currentMaxDepth;
        }

        // FASE 7: Crear conexión visual con el padre si existe
        CreateConnectionToParent(placedNode);

        // MEJORA 1: Destruir zonas hipotéticas del padre (si las tiene)
        DestroyHypotheticalZonesOfParent(placedNode);

        // FASE 5: Crear PlacementZones para los hijos de este nodo
        CreatePlacementZonesForChildren(placedNode);

        DebugLog($"📊 Progreso: {nodesPlacedCount}/{allNodes.Count} nodos colocados");

        // MEJORA 1: Si todos los nodos fueron colocados, destruir zonas hipotéticas restantes
        if (nodesPlacedCount == allNodes.Count)
        {
            DestroyAllHypotheticalZones();
        }

        // Limpiar referencia al nodo actual
        currentSpawnedNode = null;

        // Spawnear el siguiente nodo
        if (nodesToSpawn.Count > 0)
        {
            DebugLog("➡️ Spawneando el siguiente nodo...");
            SpawnNextNode();
        }
        else
        {
            DebugLog("🎊 ¡FELICIDADES! ¡Árbol BST completado!");
        }
    }

    /// <summary>
    /// Callback público que se llama cuando un nodo es colocado incorrectamente.
    /// FASE 2+3 MEJORADA: Espera 3.05s para que el nodo con error complete su animación y se destruya.
    /// </summary>
    /// <param name="incorrectNode">El nodo que fue colocado incorrectamente</param>
    public void OnNodePlacedIncorrectly(BSTNode incorrectNode)
    {
        DebugLog($"❌ Nodo {incorrectNode.nodeValue} colocado incorrectamente");

        // Re-añadir el nodo al inicio de la cola para intentarlo de nuevo
        // NOTA: Usamos una nueva queue temporal para ponerlo al principio
        Queue<BSTNode> tempQueue = new Queue<BSTNode>();
        tempQueue.Enqueue(incorrectNode);
        
        // Añadir el resto de nodos después
        while (nodesToSpawn.Count > 0)
        {
            tempQueue.Enqueue(nodesToSpawn.Dequeue());
        }
        
        nodesToSpawn = tempQueue;

        DebugLog($"🔄 Nodo {incorrectNode.nodeValue} re-añadido a la cola");

        // Limpiar referencia al nodo actual
        currentSpawnedNode = null;

        // FASE 2+3 MEJORADA: Spawn con delay configurable
        // - ErrorFeedbackSequence() dura 4s completos antes de llamar a este método
        // - El nodo se destruye ANTES de notificar al Manager
        // - Por lo tanto, podemos spawnear casi inmediatamente (0.05s por defecto)
        // - AJUSTABLE: Modifica "Error Respawn Delay" en el Inspector de BSTTreeManager
        DebugLog($"⏱️ Spawneando nuevo nodo en {errorRespawnDelay}s");
        StartCoroutine(SpawnNodeAfterDelay(errorRespawnDelay));
    }

    /// <summary>
    /// Corrutina para spawnear un nodo después de un delay.
    /// ÚTIL PARA: Dar tiempo a que el nodo incorrecto se destruya antes de crear uno nuevo.
    /// </summary>
    /// <param name="delay">Tiempo de espera en segundos</param>
    private System.Collections.IEnumerator SpawnNodeAfterDelay(float delay)
    {
        yield return new UnityEngine.WaitForSeconds(delay);
        SpawnNextNode();
    }

    // ============================================================
    // MÉTODOS PÚBLICOS (para otras fases)
    // ============================================================

    /// <summary>
    /// Obtiene la raíz del árbol.
    /// ÚTIL PARA: Otras clases que necesiten acceder al árbol.
    /// </summary>
    /// <returns>Nodo raíz del BST</returns>
    public BSTNode GetRootNode()
    {
        return rootNode;
    }

    /// <summary>
    /// Obtiene todos los nodos del árbol.
    /// </summary>
    /// <returns>Lista de todos los nodos</returns>
    public List<BSTNode> GetAllNodes()
    {
        return allNodes;
    }

    /// <summary>
    /// Obtiene el número total de nodos en el árbol.
    /// </summary>
    /// <returns>Cantidad de nodos</returns>
    public int GetNodeCount()
    {
        return allNodes.Count;
    }

    /// <summary>
    /// Obtiene la posición del spawn point.
    /// </summary>
    /// <returns>Posición donde aparecen nodos nuevos</returns>
    public Vector3 GetSpawnPosition()
    {
        if (spawnPoint != null)
        {
            return spawnPoint.position;
        }
        return defaultSpawnPosition;
    }

    // ============================================================
    // DEBUG Y VISUALIZACIÓN
    // ============================================================

    /// <summary>
    /// Imprime la estructura del árbol en consola.
    /// ÚTIL PARA: Verificar que el árbol se construyó correctamente.
    /// </summary>
    private void PrintTreeStructure()
    {
        DebugLog("========================================");
        DebugLog("📊 ESTRUCTURA DEL ÁRBOL BST:");
        DebugLog("========================================");
        
        foreach (BSTNode node in allNodes)
        {
            DebugLog(node.ToString());
        }
        
        DebugLog("========================================");
    }

    /// <summary>
    /// Método helper para logs de debug condicionales.
    /// Solo imprime si enableDebugLogs está activado.
    /// </summary>
    /// <param name="message">Mensaje a imprimir</param>
    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[BSTTreeManager] {message}");
        }
    }

    // ============================================================
    // SISTEMA DE CONTROL DE ALTURA DEL ÁRBOL
    // ============================================================

    /// <summary>
    /// Actualiza la altura del árbol completo moviendo todos los elementos.
    /// Este método es llamado por TreeHeightController cuando el usuario
    /// presiona los botones de subir/bajar árbol.
    /// </summary>
    /// <param name="newHeight">Nueva altura en el eje Y para la raíz del árbol</param>
    /// <param name="deltaHeight">Diferencia de altura (positivo = subir, negativo = bajar)</param>
    public void UpdateTreeHeight(float newHeight, float deltaHeight)
    {
        DebugLog($"🔄 Actualizando altura del árbol: {treeRootPosition.y:F2}m → {newHeight:F2}m (Δ{deltaHeight:+0.00;-0.00}m)");

        // PASO 1: Actualizar posición raíz del árbol
        treeRootPosition.y = newHeight;

        // PASO 2: Actualizar targetPosition de todos los nodos
        foreach (BSTNode node in allNodes)
        {
            if (node != null)
            {
                Vector3 oldTargetPos = node.targetPosition;
                Vector3 newTargetPos = node.targetPosition;
                newTargetPos.y += deltaHeight;
                node.targetPosition = newTargetPos;
                
                // DEBUG (11 Nov 2025): Log para detectar inconsistencias
                if (node.visualTransform != null)
                {
                    float difference = Mathf.Abs(node.visualTransform.position.y - oldTargetPos.y);
                    if (difference > 0.01f)
                    {
                        DebugLog($"   ⚠️ INCONSISTENCIA Nodo {node.nodeValue}: targetPos.y={oldTargetPos.y:F2}, visual.y={node.visualTransform.position.y:F2}, diff={difference:F2}");
                    }
                }
            }
        }

        // PASO 3: Mover nodos visuales ya colocados
        int movedNodes = 0;
        foreach (BSTNode node in allNodes)
        {
            if (node != null && node.isPlaced && node.visualTransform != null)
            {
                Vector3 newPos = node.visualTransform.position;
                newPos.y += deltaHeight;
                node.visualTransform.position = newPos;
                movedNodes++;
            }
        }
        DebugLog($"   ✅ {movedNodes} nodos visuales movidos");

        // PASO 4: Mover PlacementZones (normales e hipotéticas)
        int movedZones = 0;
        foreach (PlacementZone zone in allPlacementZones)
        {
            if (zone != null)
            {
                Vector3 newZonePos = zone.transform.position;
                newZonePos.y += deltaHeight;
                zone.transform.position = newZonePos;
                movedZones++;
            }
        }
        DebugLog($"   ✅ {movedZones} PlacementZones movidas");

        // PASO 5: NO mover el nodo spawneado actual (el que está sobre la mesa)
        // RAZÓN: El nodo actual debe permanecer en la mesa para que el usuario pueda agarrarlo.
        // Solo movemos nodos que YA fueron colocados correctamente en el árbol.
        /*
        if (currentSpawnedNode != null && currentSpawnedNode.visualTransform != null)
        {
            Vector3 currentSpawnPos = currentSpawnedNode.visualTransform.position;
            currentSpawnPos.y += deltaHeight;
            currentSpawnedNode.visualTransform.position = currentSpawnPos;
            DebugLog($"   ✅ Nodo actual spawneado movido");
        }
        */
        DebugLog($"   ℹ️ Nodo actual spawneado NO movido (debe permanecer en la mesa)");

        // NOTA: NO es necesario actualizar LineRenderers porque su Update()
        // los mantiene sincronizados automáticamente con las posiciones de los nodos

        DebugLog($"✅ Altura del árbol actualizada correctamente");
    }

    // ============================================================
    // FASE 7: SISTEMA DE CONEXIONES VISUALES (LineRenderers)
    // ============================================================

    /// <summary>
    /// FASE 7: Crea una conexión visual (LineRenderer) entre un nodo hijo y su padre.
    /// Esta función se llama automáticamente cuando un nodo es colocado correctamente.
    /// FASE 2.1: Método ahora público para permitir acceso desde Exercise classes.
    /// </summary>
    /// <param name="childNode">El nodo hijo que acaba de ser colocado</param>
    public void CreateConnectionToParent(BSTNode childNode)
    {
        // Solo crear conexión si el nodo tiene un padre
        if (childNode.parentNode == null)
        {
            DebugLog($"ℹ️ Nodo {childNode.nodeValue} es la raíz, no necesita conexión");
            return;
        }

        // Determinar si es hijo izquierdo o derecho
        bool isLeftChild = (childNode.parentNode.leftChild == childNode);
        
        DebugLog($"🔗 Creando conexión {(isLeftChild ? "izquierda" : "derecha")} entre {childNode.parentNode.nodeValue} → {childNode.nodeValue}");

        // Crear el GameObject para la conexión
        GameObject connectionObj = new GameObject($"Connection_{childNode.parentNode.nodeValue}_to_{childNode.nodeValue}");
        connectionObj.transform.SetParent(transform); // Hacerlo hijo del TreeManager

        // Añadir el componente NodeConnectionRenderer
        NodeConnectionRenderer connection = connectionObj.AddComponent<NodeConnectionRenderer>();
        
        // Inicializar la conexión con todas las propiedades configuradas
        connection.Initialize(
            childNode.parentNode,      // Nodo padre (BSTNode)
            childNode,                 // Nodo hijo (BSTNode)
            isLeftChild,               // ¿Es hijo izquierdo? (bool)
            leftConnectionColor,       // Color para conexiones izquierdas
            rightConnectionColor,      // Color para conexiones derechas
            lineWidth,                 // Grosor de la línea
            enableLineEmission,        // ¿Habilitar emisión de luz?
            emissionIntensity          // Intensidad de la emisión
        );

        // Guardar la conexión en la lista
        allConnections.Add(connection);

        DebugLog($"✅ Conexión creada. Total de conexiones: {allConnections.Count}");
    }

    /// <summary>
    /// FASE 7: Destruye todas las conexiones visuales.
    /// Útil para limpiar antes de reiniciar el árbol.
    /// </summary>
    private void ClearAllConnections()
    {
        DebugLog($"🧹 Limpiando {allConnections.Count} conexiones...");

        foreach (NodeConnectionRenderer connection in allConnections)
        {
            if (connection != null)
            {
                Destroy(connection.gameObject);
            }
        }

        allConnections.Clear();
        DebugLog("✅ Todas las conexiones han sido destruidas");
    }

    /// <summary>
    /// Actualiza los colores de todas las conexiones existentes.
    /// Útil cuando se cambian los colores en el Inspector durante runtime.
    /// </summary>
    public void UpdateAllConnectionColors()
    {
        DebugLog($"🎨 Actualizando colores de {allConnections.Count} conexiones...");

        foreach (NodeConnectionRenderer connection in allConnections)
        {
            if (connection != null)
            {
                connection.UpdateColors(leftConnectionColor, rightConnectionColor);
            }
        }

        DebugLog("✅ Colores actualizados en todas las conexiones");
    }

    /// <summary>
    /// Actualiza el grosor de todas las conexiones existentes.
    /// Útil cuando se cambia el grosor en el Inspector durante runtime.
    /// </summary>
    public void UpdateAllLineWidths()
    {
        DebugLog($"📏 Actualizando grosor de {allConnections.Count} conexiones a {lineWidth:F3}m...");

        foreach (NodeConnectionRenderer connection in allConnections)
        {
            if (connection != null)
            {
                connection.UpdateLineWidth(lineWidth);
            }
        }

        DebugLog("✅ Grosor actualizado en todas las conexiones");
    }

    /// <summary>
    /// Actualiza la emisión de luz de todas las conexiones existentes.
    /// Útil cuando se cambia la emisión en el Inspector durante runtime.
    /// </summary>
    public void UpdateAllEmissions()
    {
        DebugLog($"💡 Actualizando emisión de {allConnections.Count} conexiones...");

        foreach (NodeConnectionRenderer connection in allConnections)
        {
            if (connection != null)
            {
                connection.UpdateEmission(enableLineEmission, emissionIntensity);
            }
        }

        DebugLog($"✅ Emisión actualizada: {(enableLineEmission ? "ON" : "OFF")}, Intensidad: {emissionIntensity:F2}");
    }

    /// <summary>
    /// Actualiza todas las propiedades visuales de las conexiones (colores, grosor, emisión).
    /// Método conveniente que llama a todos los métodos de actualización.
    /// </summary>
    public void UpdateAllConnectionProperties()
    {
        DebugLog($"🔄 Actualizando todas las propiedades de {allConnections.Count} conexiones...");
        
        UpdateAllConnectionColors();
        UpdateAllLineWidths();
        UpdateAllEmissions();
        
        DebugLog("✅ Todas las propiedades actualizadas");
    }

    // ============================================================
    // FASE 3 - TAREA 3.2 + 3.3: SISTEMA DE ELIMINACION VISUAL CON REORGANIZACION
    // ============================================================

    /// <summary>
    /// FASE 3 - TAREA 3.2 + 3.3: Elimina un nodo del arbol (logica + visual + reorganizacion).
    /// Este metodo integra el algoritmo de eliminacion con la destruccion del GameObject
    /// y la reorganizacion visual del arbol.
    /// 
    /// SECUENCIA:
    /// 1. Guardar informacion del nodo antes de eliminarlo
    /// 2. Ejecutar algoritmo de eliminacion con detalles (caso, nodo afectado)
    /// 3. Actualizar referencia a rootNode si cambio
    /// 4. Destruir conexiones visuales del nodo eliminado
    /// 5. Destruir GameObject del nodo (Caso 1 y 2) o actualizar texto (Caso 3)
    /// 6. Actualizar lista de nodos
    /// 7. TAREA 3.3: Reorganizar visualmente (mover nodos, crear conexiones)
    /// 8. Actualizar todas las conexiones restantes
    /// </summary>
    /// <param name="nodeToDelete">Nodo logico a eliminar</param>
    public void DeleteNodeVisual(BSTNode nodeToDelete)
    {
        if (nodeToDelete == null)
        {
            Debug.LogWarning("⚠️ DeleteNodeVisual: nodo es null");
            return;
        }

        // PASO 1: Guardar informacion antes de la eliminacion
        int originalValue = nodeToDelete.nodeValue;
        Vector3 originalPosition = nodeToDelete.targetPosition;
        GameObject originalGameObject = nodeToDelete.gameObject;
        
        // ⭐ NUEVO (11 Nov 2025 - FIX CASO 3 - Versión 4 FINAL):
        // Para Caso 3, necesitamos encontrar el GameObject del SUCESOR ORIGINAL 
        // ANTES de ejecutar el algoritmo (porque el algoritmo destruye el sucesor lógicamente)
        GameObject successorOriginalGameObject = null;
        BSTNodeVisual successorOriginalVisual = null;
        BSTNode successorLogicalNode = null;  // ⭐ NUEVO (11 Nov 2025 - FIX TREE HEIGHT BUG): Guardar nodo lógico del sucesor
        
        // Detectar si será Caso 3 (nodo con dos hijos)
        bool willBeCaseThree = (nodeToDelete.leftChild != null && nodeToDelete.rightChild != null);
        
        if (willBeCaseThree)
        {
            // Encontrar el sucesor inorden ANTES de ejecutar el algoritmo
            BSTNode successorNode = BSTDeletionAlgorithm.FindInorderSuccessor(nodeToDelete);
            
            if (successorNode != null && successorNode.visualTransform != null)
            {
                successorOriginalGameObject = successorNode.visualTransform.gameObject;
                successorOriginalVisual = successorNode.visualTransform.GetComponent<BSTNodeVisual>();
                successorLogicalNode = successorNode;  // ⭐ GUARDAR referencia al nodo lógico del sucesor
                DebugLog($"🔍 PRE-ELIMINACION: Sucesor original identificado: {successorOriginalGameObject.name} (valor {successorNode.nodeValue})");
            }
            else
            {
                Debug.LogError($"❌ ERROR PRE-ELIMINACION: No se pudo encontrar GameObject del sucesor original");
            }
        }
        
        DebugLog($"🗑️ INICIANDO ELIMINACION VISUAL de nodo {originalValue}");

        // PASO 2: Ejecutar algoritmo de eliminacion CON DETALLES (Tarea 3.3)
        DeletionResult deletionInfo = BSTDeletionAlgorithm.DeleteNodeWithDetails(nodeToDelete, rootNode);
        
        DebugLog($"📊 Resultado de eliminacion: Caso {deletionInfo.deletionCase}, Nodo afectado: {(deletionInfo.affectedNode != null ? deletionInfo.affectedNode.nodeValue.ToString() : "null")}");

        // PASO 3: Determinar si fue Caso 3 (valor cambio)
        bool wasCaseThree = (deletionInfo.deletionCase == 3);
        
        if (wasCaseThree)
        {
            DebugLog($"📝 Caso 3 detectado: Mover sucesor {nodeToDelete.nodeValue} a posición de nodo eliminado {originalValue}");
            
            // ⭐ CORRECCIÓN BUG CASO 3 (11 Nov 2025 - VERSIÓN 4 FINAL):
            // PROBLEMA VERSIÓN 3:
            // - deletionInfo.affectedNode apunta al MISMO nodo eliminado (que cambió de valor 70→80)
            // - deletionInfo.affectedNode.visualTransform = BSTNodeVisual_70 (el nodo arrastrado)
            // - Se intentaba mover BSTNodeVisual_70 (que ya fue destruido)
            // - ❌ BSTNodeVisual_80 original NUNCA se movía
            //
            // EVIDENCIA PRUEBA 29:
            // Logs: "🎯 Sucesor encontrado: BSTNodeVisual_70 (valor 80)" ← INCORRECTO
            // Debería: "🎯 Sucesor encontrado: BSTNodeVisual_80 (valor 80)" ← CORRECTO
            //
            // ANÁLISIS CAUSA RAÍZ:
            // BSTDeletionAlgorithm.DeleteNodeWithTwoChildren():
            // 1. Copia valor del sucesor al nodo eliminado (70 → 80)
            // 2. Elimina el sucesor lógicamente
            // 3. Retorna affectedNode = nodeToDelete (el nodo que cambió valor)
            // ❌ NO retorna el GameObject visual del sucesor ORIGINAL
            //
            // SOLUCIÓN VERSIÓN 4:
            // - Encontrar GameObject del sucesor ANTES de ejecutar el algoritmo
            // - Guardar en successorOriginalGameObject (línea ~1845)
            // - Usar esta referencia guardada para mover el nodo
            
            // 1. USAR GameObject del SUCESOR ORIGINAL (guardado ANTES del algoritmo)
            GameObject successorGameObject = successorOriginalGameObject;
            BSTNodeVisual successorVisual = successorOriginalVisual;
            
            if (successorGameObject != null)
            {
                DebugLog($"🎯 Usando sucesor original guardado: {successorGameObject.name}");
            }
            else
            {
                Debug.LogError($"❌ ERROR: No se guardó referencia al sucesor original antes del algoritmo");
            }
            
            // 2. DESTRUIR GameObject del NODO ELIMINADO (el que usuario arrastró)
            GameObject deletedNodeGameObject = null;
            if (nodeToDelete.visualTransform != null)
            {
                deletedNodeGameObject = nodeToDelete.visualTransform.gameObject;
                DebugLog($"💥 Destruyendo GameObject del nodo eliminado: {deletedNodeGameObject.name}");
                
                // Desactivar inmediatamente (para que desaparezca de escena)
                deletedNodeGameObject.SetActive(false);
                
                // Destruir GameObject
                Destroy(deletedNodeGameObject);
                DebugLog($"✅ GameObject eliminado destruido: {deletedNodeGameObject.name}");
            }
            else
            {
                Debug.LogWarning($"⚠️ No se encontró visualTransform para nodo eliminado {originalValue}");
            }
            
            // 3. MOVER GameObject del SUCESOR a posición del nodo eliminado
            if (successorGameObject != null)
            {
                DebugLog($"📍 Moviendo sucesor {successorGameObject.name} a posición del eliminado: {originalPosition}");
                
                // Mover Transform.position
                successorGameObject.transform.position = originalPosition;
                
                // RESETEAR rotación (puede estar rotado si fue agarrado antes)
                successorGameObject.transform.rotation = Quaternion.Euler(0f, nodeRotationY, 0f);
                DebugLog($"� Rotación reseteada a (0, 0, 0)");
                
                // RESETEAR color a verde (puede estar en naranja si estuvo en zona de eliminación)
                if (successorVisual != null)
                {
                    // Acceder al material y cambiar color a verde (estado correcto/colocado)
                    Renderer successorRenderer = successorGameObject.GetComponent<Renderer>();
                    if (successorRenderer != null && successorRenderer.material != null)
                    {
                        Color customGreenColor = new Color(0f, 1f, 0f, 1f); // Verde brillante
                        successorRenderer.material.SetColor("_Color", customGreenColor);
                        DebugLog($"🎨 Color reseteado a VERDE (estado correcto)");
                    }
                    else
                    {
                        Debug.LogWarning($"⚠️ No se pudo resetear color del sucesor (Renderer no encontrado)");
                    }
                }
                
                DebugLog($"✅ Sucesor original {successorGameObject.name} reposicionado correctamente");
            }
            else
            {
                Debug.LogError($"❌ ERROR: No se pudo mover sucesor original (GameObject es null)");
            }
            
            // En caso 3, NO destruimos el GameObject original aquí (ya lo destruimos arriba)
            DebugLog($"ℹ️ Caso 3 completado (V4): Nodo {originalValue} destruido, sucesor ORIGINAL movido a su lugar");
            
            // ⚠️ IMPORTANTE (11 Nov 2025 - FIX CONEXIONES):
            // En Caso 3, el nodo lógico nodeToDelete ahora tiene el valor del sucesor (80)
            // PERO su visualTransform apunta al GameObject que acabamos de MOVER
            // Necesitamos actualizar visualTransform para que apunte al GameObject correcto
            if (successorOriginalGameObject != null)
            {
                // Actualizar visualTransform del nodo lógico para que apunte al sucesor movido
                nodeToDelete.visualTransform = successorOriginalGameObject.transform;
                DebugLog($"🔄 visualTransform actualizado: nodeToDelete ahora apunta a {successorOriginalGameObject.name}");
            }
        }
        else
        {
            // Caso 1 o 2: Destruir GameObject original
            DebugLog($"💥 Destruyendo GameObject del nodo {originalValue}");
            
            // CRÍTICO: Buscar el GameObject VISUAL (BSTNodeVisual_X) para desactivarlo
            GameObject visualGameObject = null;
            
            // Opción 1: Usar visualTransform si está asignado
            if (nodeToDelete.visualTransform != null)
            {
                visualGameObject = nodeToDelete.visualTransform.gameObject;
                DebugLog($"🔍 GameObject visual encontrado via visualTransform: {visualGameObject.name}");
            }
            // Opción 2: Buscar BSTNodeVisual component
            else
            {
                BSTNodeVisual visual = FindObjectsOfType<BSTNodeVisual>()
                    .FirstOrDefault(v => v.logicNode == nodeToDelete);
                
                if (visual != null)
                {
                    visualGameObject = visual.gameObject;
                    DebugLog($"🔍 GameObject visual encontrado via BSTNodeVisual: {visualGameObject.name}");
                }
            }
            
            // Desactivar GameObject VISUAL inmediatamente
            if (visualGameObject != null)
            {
                visualGameObject.SetActive(false);
                DebugLog($"👻 GameObject VISUAL desactivado inmediatamente: {visualGameObject.name}");
                
                // Destruir GameObject visual
                Destroy(visualGameObject);
                DebugLog($"🗑️ GameObject VISUAL marcado para destrucción: {visualGameObject.name}");
            }
            else
            {
                Debug.LogWarning($"⚠️ No se encontró GameObject visual para nodo {originalValue}");
            }
            
            // También destruir el GameObject lógico
            if (originalGameObject != null)
            {
                Destroy(originalGameObject);
                DebugLog($"🗑️ GameObject LÓGICO marcado para destrucción: {originalGameObject.name}");
            }
        }

        // PASO 4: Actualizar referencia a raiz si cambio
        if (deletionInfo.newRoot != rootNode)
        {
            DebugLog($"👑 Raiz cambiada: {(rootNode != null ? rootNode.nodeValue.ToString() : "null")} → {(deletionInfo.newRoot != null ? deletionInfo.newRoot.nodeValue.ToString() : "null")}");
            rootNode = deletionInfo.newRoot;
        }

        // PASO 5: Destruir conexiones visuales del nodo eliminado
        // ⚠️ IMPORTANTE (11 Nov 2025 - FIX CASO 3 CONEXIONES):
        // En Caso 3, necesitamos destruir las conexiones ANTES de llamar a ReorganizeAfterDeletion
        // porque ReorganizeAfterDeletion creará nuevas conexiones en las posiciones correctas
        if (!wasCaseThree)
        {
            // Caso 1 y 2: Destruir conexiones normalmente
            DestroyNodeConnections(nodeToDelete);
        }
        else
        {
            // Caso 3: Destruir TODAS las conexiones relacionadas con el nodo eliminado Y el sucesor
            // porque vamos a recrearlas en las posiciones correctas
            DebugLog($"🔗 Caso 3: Destruyendo conexiones del nodo eliminado {originalValue} y del sucesor...");
            
            // Buscar y destruir conexiones basándonos en los GameObjects visuales, no en nodos lógicos
            List<NodeConnectionRenderer> connectionsToDestroy = new List<NodeConnectionRenderer>();
            
            foreach (var connection in allConnections)
            {
                if (connection != null)
                {
                    // Destruir conexiones que involucran al nodo eliminado o al sucesor
                    bool involveDeletedNode = false;
                    
                    // Verificar si la conexión involucra al nodo eliminado (70) o al sucesor (80)
                    if (connection.parentNode != null)
                    {
                        // Comparar por valor porque el nodo lógico ya cambió
                        if (connection.parentNode.nodeValue == originalValue || 
                            connection.parentNode.nodeValue == nodeToDelete.nodeValue)
                        {
                            involveDeletedNode = true;
                        }
                    }
                    
                    if (connection.childNode != null && !involveDeletedNode)
                    {
                        if (connection.childNode.nodeValue == originalValue || 
                            connection.childNode.nodeValue == nodeToDelete.nodeValue)
                        {
                            involveDeletedNode = true;
                        }
                    }
                    
                    if (involveDeletedNode)
                    {
                        connectionsToDestroy.Add(connection);
                    }
                }
            }
            
            // Destruir las conexiones encontradas
            foreach (var connection in connectionsToDestroy)
            {
                allConnections.Remove(connection);
                if (connection.gameObject != null)
                {
                    Destroy(connection.gameObject);
                }
            }
            
            DebugLog($"🔗 {connectionsToDestroy.Count} conexiones destruidas para Caso 3");
        }

        // PASO 6: Remover nodo de la lista
        if (!wasCaseThree && allNodes.Contains(nodeToDelete))
        {
            allNodes.Remove(nodeToDelete);
            DebugLog($"✅ Nodo {originalValue} removido de allNodes (quedan {allNodes.Count})");
        }
        
        // PASO 6.1 (11 Nov 2025 - FIX TREE HEIGHT BUG): 
        // En Caso 3, eliminar el nodo sucesor fantasma de allNodes
        // Este nodo fue eliminado lógicamente por el algoritmo pero aún existe en allNodes
        // causando que UpdateTreeHeight() mueva el GameObject dos veces
        if (wasCaseThree && successorLogicalNode != null && allNodes.Contains(successorLogicalNode))
        {
            allNodes.Remove(successorLogicalNode);
            DebugLog($"🗑️ Nodo sucesor fantasma (valor {successorLogicalNode.nodeValue}) removido de allNodes (quedan {allNodes.Count})");
        }
        
        // ⭐ NUEVO (11 Nov 2025 - FIX TREE HEIGHT BUG):
        // En Caso 3, el nodo lógico del SUCESOR ORIGINAL todavía existe en allNodes
        // pero ya fue eliminado lógicamente del árbol. Necesitamos removerlo de allNodes
        // para evitar que UpdateTreeHeight() lo procese y cause movimiento doble.
        if (wasCaseThree && successorLogicalNode != null && allNodes.Contains(successorLogicalNode))
        {
            allNodes.Remove(successorLogicalNode);
            DebugLog($"🗑️ Nodo sucesor fantasma (valor {successorLogicalNode.nodeValue}) removido de allNodes (quedan {allNodes.Count})");
            DebugLog($"   Razón: El sucesor fue eliminado lógicamente pero su BSTNode seguía en la lista");
        }

        // PASO 7 - TAREA 3.3: Reorganizar visualmente el arbol
        DebugLog($"🎬 Iniciando reorganizacion visual (Tarea 3.3)...");
        DeletionAnimationController.ReorganizeAfterDeletion(
            originalValue,
            deletionInfo.affectedNode,
            deletionInfo.deletionCase,
            originalPosition,
            this
        );

        // PASO 8: Actualizar todas las conexiones restantes
        UpdateAllConnectionsAfterDeletion();

        DebugLog($"✅ ELIMINACION VISUAL COMPLETADA para nodo {originalValue}");
    }

    /// <summary>
    /// Destruye las conexiones visuales (LineRenderers) asociadas a un nodo.
    /// </summary>
    /// <param name="node">Nodo cuyas conexiones se destruiran</param>
    private void DestroyNodeConnections(BSTNode node)
    {
        if (node == null) return;

        // Buscar y destruir conexiones donde este nodo aparece como padre O hijo
        List<NodeConnectionRenderer> connectionsToDestroy = new List<NodeConnectionRenderer>();

        foreach (var connection in allConnections)
        {
            if (connection != null)
            {
                // Destruir si el nodo es el hijo (conexión entrante)
                bool isChild = (connection.childNode == node);
                
                // Destruir si el nodo es el padre (conexión saliente)
                bool isParent = (connection.parentNode == node);
                
                if (isChild || isParent)
                {
                    connectionsToDestroy.Add(connection);
                }
            }
        }

        // Destruir las conexiones encontradas
        foreach (var connection in connectionsToDestroy)
        {
            allConnections.Remove(connection);
            if (connection.gameObject != null)
            {
                Destroy(connection.gameObject);
            }
        }

        DebugLog($"🔗 {connectionsToDestroy.Count} conexiones destruidas para nodo {node.nodeValue}");
    }

    /// <summary>
    /// Actualiza todas las conexiones despues de una eliminacion.
    /// Recrea conexiones si es necesario.
    /// </summary>
    private void UpdateAllConnectionsAfterDeletion()
    {
        DebugLog("🔄 Actualizando conexiones despues de eliminacion...");

        // Actualizar posiciones de todos los LineRenderers existentes
        foreach (var connection in allConnections)
        {
            if (connection != null)
            {
                connection.UpdateConnectionPositions();
            }
        }

        DebugLog($"✅ {allConnections.Count} conexiones actualizadas");
    }

    /// <summary>
    /// Dibuja gizmos en la vista de Scene para visualizar el árbol.
    /// PARA PRINCIPIANTES: Verás esferas y líneas en el editor mostrando la estructura.
    /// </summary>
    void OnDrawGizmos()
    {
        if (!Application.isPlaying || allNodes == null || allNodes.Count == 0)
            return;

        // Dibujar esferas en las posiciones target de cada nodo
        foreach (BSTNode node in allNodes)
        {
            // Color según si está colocado o no
            Gizmos.color = node.isPlaced ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(node.targetPosition, 0.1f);

            // Dibujar líneas hacia los hijos
            if (node.leftChild != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(node.targetPosition, node.leftChild.targetPosition);
            }
            
            if (node.rightChild != null)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawLine(node.targetPosition, node.rightChild.targetPosition);
            }
        }

        // Dibujar el spawn point
        Vector3 spawnPos = GetSpawnPosition();
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(spawnPos, Vector3.one * 0.2f);
    }
}
