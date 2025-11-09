using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Controlador principal del sistema de arbol binario de busqueda (BST)
//
// RESPONSABILIDADES:
// 1. Generar el arbol BST predefinido con valores fijos
// 2. Calcular posiciones 3D para cada nodo segun reglas BST
// 3. Gestionar el spawn de nodos (uno por uno)
// 4. Validar colocacion correcta de nodos
//
// - Este script debe estar en un GameObject vacio en la escena
// - Es el "cerebro" que coordina todo el sistema BST
// - Se ejecuta al iniciar la escena y construye el arbol
public class BSTTreeManager : MonoBehaviour
{
    // ============================================================
    // SINGLETON PATTERN (solo puede haber un BSTTreeManager)
    // ============================================================
    
    // Instancia unica del manager. Permite acceder desde cualquier script con:
    // BSTTreeManager.Instance
    public static BSTTreeManager Instance { get; private set; }

    // ============================================================
    // CONFIGURACION DEL ARBOL (visible en Inspector)
    // ============================================================
    
    [Header("Configuracion del Arbol BST")]
    [Tooltip("Valores fijos del arbol BST en el orden de insercion. NO modificar para MVP.")]
    public int[] predefinedValues = { 50, 30, 70, 20, 40, 60, 80 };

    [Header("Espaciado entre Nodos (OBSOLETO - Ver Mejora 3)")]
    [Tooltip("OBSOLETO: Ahora se usa baseConnectionDistance y baseConnectionAngle")]
    public float horizontalSpacing = 0.5f;

    [Tooltip("OBSOLETO: Ahora se usa baseConnectionDistance y baseConnectionAngle")]
    public float verticalSpacing = 0.25f;

    [Header("Espaciado Dinamico (MEJORA 3)")]
    [Tooltip("Distancia base de las conexiones entre padre-hijo (metros)")]
    [Range(0.3f, 2f)]
    public float baseConnectionDistance = 0.65f;

    [Tooltip("Angulo base de inclinacion de las conexiones (grados)")]
    [Range(10f, 60f)]
    public float baseConnectionAngle = 30f;

    [Tooltip("OBSOLETO: Angulo minimo - ya no se usa para evitar superposiciones en niveles profundos")]
    [Range(1f, 10f)]
    public float minimumAngle = 3f;

    [Header("Posicion del Arbol en la Escena")]
    [Tooltip("Posicion central donde se ubicara la raiz del arbol")]
    public Vector3 treeRootPosition = new Vector3(0f, 1.5f, 2f);

    [Header("Punto de Spawn de Nodos")]
    [Tooltip("Posicion donde apareceran los nodos nuevos (mesa/pedestal)")]
    public Transform spawnPoint;

    [Tooltip("Posicion por defecto si no se asigna un spawn point")]
    public Vector3 defaultSpawnPosition = new Vector3(-1f, 1f, 1.5f);

    // ============================================================
    // PREFABS Y RECURSOS (FASE 3)
    // ============================================================
    
    [Header("Prefabs (FASE 3)")]
    [Tooltip("Prefab del nodo BST interactivo")]
    public GameObject nodePrefab;

    [Tooltip("Prefab de la PlacementZone (se creara automaticamente si esta vacio)")]
    public GameObject placementZonePrefab;

    [Header("Configuracion de Error (FASE 2+3)")]
    [Tooltip("Delay para spawnear nuevo nodo despues de error (segundos). 0.05s = casi instantaneo")]
    [Range(0f, 5f)]
    public float errorRespawnDelay = 0.05f;

    [Header("Configuracion Global de PlacementZones")]
    [Tooltip("Escala global para todas las PlacementZones (visual sphere helper)")]
    public Vector3 globalPlacementZoneScale = new Vector3(1f, 1f, 1f);

    [Tooltip("Radio de deteccion global para todas las PlacementZones (en metros)")]
    [Range(0.1f, 1f)]
    public float globalDetectionRadius = 0.3f;

    [Header("Colores de Conexiones (LineRenderers)")]
    [Tooltip("Color de las lineas de conexion hacia el hijo IZQUIERDO (valores menores)")]
    public Color leftConnectionColor = new Color(0f, 1f, 1f, 1f); // Cyan por defecto

    [Tooltip("Color de las lineas de conexion hacia el hijo DERECHO (valores mayores)")]
    public Color rightConnectionColor = new Color(1f, 0f, 1f, 1f); // Magenta por defecto

    [Header("Grosor de Conexiones")]
    [Tooltip("Grosor (ancho) de las lineas de conexion en metros")]
    [Range(0.01f, 0.2f)]
    public float lineWidth = 0.03f; // 3cm por defecto

    [Header("Emision de Luz (Efecto LED Brillante)")]
    [Tooltip("¿Habilitar efecto de luz brillante en las lineas (como LEDs)?")]
    public bool enableLineEmission = true;

    [Tooltip("Intensidad de la emision de luz (brillo). Valores altos = mas brillante")]
    [Range(0f, 5f)]
    public float emissionIntensity = 1.5f;

    // ============================================================
    // REFERENCIAS INTERNAS (FASE 2.1: Ahora publicas para ejercicios)
    // ============================================================
    
    // Referencia al nodo raiz del arbol (el primer nodo, valor 50)
    // FASE 2.1: Publico para permitir acceso desde Exercise classes
    public BSTNode rootNode;

    // Lista de TODOS los nodos del arbol, en orden de creacion
    // Util para iterar sobre todos los nodos
    // FASE 2.1: Publico para permitir acceso desde Exercise classes
    public List<BSTNode> allNodes = new List<BSTNode>();

    // Lista de todas las PlacementZones creadas (una por cada nodo)
    // Se crea una zona en la posicion correcta de cada nodo
    // FASE 2.1: Publico para permitir acceso desde Exercise classes
    public List<PlacementZone> allPlacementZones = new List<PlacementZone>();

    // Cola de nodos pendientes de ser spawneados
    // El jugador debe colocar los nodos en este orden
    private Queue<BSTNode> nodesToSpawn = new Queue<BSTNode>();

    // Nodo actual que esta activo en el spawn point (esperando ser colocado)
    private BSTNode currentSpawnedNode;

    // Contador de nodos correctamente colocados
    private int nodesPlacedCount = 0;

    // Lista de todas las conexiones (LineRenderers) entre nodos
    // Cada conexion representa una linea entre un nodo padre y un hijo
    // FASE 2.1: Publico para permitir acceso desde Exercise classes
    public List<NodeConnectionRenderer> allConnections = new List<NodeConnectionRenderer>();

    // Profundidad maxima anterior del arbol (para detectar nuevos niveles)
    private int previousMaxDepth = 0;

    // ============================================================
    // DEBUG (para visualizar en consola)
    // ============================================================
    
    [Header("Debug")]
    [Tooltip("Mostrar mensajes detallados en consola durante el desarrollo")]
    public bool enableDebugLogs = true;

    // ============================================================
    // INICIALIZACION DE UNITY
    // ============================================================

    // Awake se ejecuta ANTES que Start
    // Aqui configuramos el Singleton
    void Awake()
    {
        // PATRON SINGLETON: aseguramos que solo haya una instancia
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

    // Start se ejecuta al inicio de la escena
    // Aqui construimos el arbol BST completo
    void Start()
    {
        DebugLog("========================================");
        DebugLog("🌳 INICIANDO CONSTRUCCION DEL ARBOL BST");
        DebugLog("========================================");

        // PASO 1: Validar configuracion
        if (!ValidateConfiguration())
        {
            Debug.LogError("❌ Error en configuracion del BSTTreeManager. Revisa el Inspector.");
            return;
        }

        // PASO 2: Construir el arbol completo en memoria
        BuildBSTTree();

        // PASO 3: Calcular posiciones 3D de todos los nodos
        CalculateNodePositions();

        // PASO 4: Crear solo PlacementZone de la RAIZ
        // Las zonas de los hijos se crearan dinamicamente cuando se coloque el padre
        CreateInitialPlacementZone();

        // PASO 5: Preparar cola de spawn y spawnear el primer nodo
        PrepareSpawnQueue();

        DebugLog("========================================");
        DebugLog("✅ ARBOL BST CONSTRUIDO EXITOSAMENTE");
        DebugLog($"Total de nodos: {allNodes.Count}");
        DebugLog($"Total de PlacementZones: {allPlacementZones.Count}");
        DebugLog("========================================");
    }

    // ============================================================
    // CONSTRUCCION DEL ARBOL BST
    // ============================================================

    // Valida que la configuracion sea correcta antes de construir el arbol
    private bool ValidateConfiguration()
    {
        // Verificar que haya valores predefinidos
        if (predefinedValues == null || predefinedValues.Length == 0)
        {
            Debug.LogError("❌ No hay valores predefinidos en el array 'predefinedValues'");
            return false;
        }

        // Verificar que el espaciado sea valido
        if (horizontalSpacing <= 0 || verticalSpacing <= 0)
        {
            Debug.LogError("❌ El espaciado horizontal y vertical debe ser mayor a 0");
            return false;
        }

        // Verificar que el prefab del nodo este asignado
        if (nodePrefab == null)
        {
            Debug.LogError("❌ No se ha asignado el prefab del nodo BST en el Inspector. Asigna 'BSTNodePrefab'.");
            return false;
        }

        DebugLog("✅ Configuracion validada correctamente");
        return true;
    }

    // Construye el arbol BST completo insertando los valores predefinidos
    // ALGORITMO BST:
    // - El primer valor es la raiz
    // - Valores menores van a la izquierda
    // - Valores mayores van a la derecha
    private void BuildBSTTree()
    {
        DebugLog($"🏗️ Construyendo arbol BST con {predefinedValues.Length} valores...");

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
        // El primer valor es la raiz
        if (rootNode == null)
        {
            CreateRootNode(value);
        }
        else
        {
            InsertNodeBST(value); // Metodo privado original
        }
    }

    // Metodo publico para calcular posiciones 3D de todos los nodos
    // Usado por Exercise01_Insertion despues de construir el arbol
    public void CalculateAllNodePositions(Vector3 rootPosition)
    {
        treeRootPosition = rootPosition; // Actualizar posicion raiz
        CalculateNodePositions(); // Metodo privado original
    }

    // Limpia el arbol completo (nodos, zonas, conexiones)
    // Usado por ejercicios al reiniciar
    public void ClearTree()
    {
        DebugLog("🧹 Limpiando arbol BST...");
        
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
        
        DebugLog("✅ Arbol limpiado");
    }

    // Limpia todas las conexiones visuales (LineRenderers)
    // Usado por ejercicios al reiniciar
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

    // Crea el nodo raiz del arbol (primer nodo)
    private void CreateRootNode(int value)
    {
        // Crear un GameObject vacio para el nodo raiz
        GameObject rootObject = new GameObject($"BSTNode_Root_{value}");
        rootObject.transform.SetParent(this.transform); // Organizarlo como hijo del Manager
        
        // Añadir el componente BSTNode
        rootNode = rootObject.AddComponent<BSTNode>();
        
        // Inicializar el nodo raiz
        rootNode.InitializeNode(value, 0, null); // depth=0, parent=null
        
        // Añadir a la lista de todos los nodos
        allNodes.Add(rootNode);
        
        DebugLog($"🌱 Nodo RAIZ creado: {value}");
    }

    // Inserta un nuevo nodo en el arbol siguiendo las reglas BST
    // ALGORITMO:
    // 1. Empezar desde la raiz
    // 2. Si el valor es menor, ir a la izquierda
    // 3. Si el valor es mayor, ir a la derecha
    // 4. Repetir hasta encontrar un espacio vacio
    private void InsertNodeBST(int value)
    {
        // Buscar la posicion correcta en el arbol
        BSTNode parent = FindInsertPosition(rootNode, value, 0);
        
        if (parent == null)
        {
            Debug.LogError($"❌ Error al insertar nodo {value}: no se encontro posicion");
            return;
        }

        // Crear el nuevo nodo
        GameObject nodeObject = new GameObject($"BSTNode_{value}");
        nodeObject.transform.SetParent(parent.transform); // Hijo del nodo padre
        
        BSTNode newNode = nodeObject.AddComponent<BSTNode>();
        newNode.InitializeNode(value, parent.treeDepth + 1, parent);
        
        // Asignar como hijo izquierdo o derecho segun el valor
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

    // Encuentra la posicion donde debe insertarse un nuevo nodo
    // Metodo recursivo que recorre el arbol
    private BSTNode FindInsertPosition(BSTNode currentNode, int value, int depth)
    {
        // Seguridad: evitar recursion infinita
        if (depth > 10)
        {
            Debug.LogError("❌ Profundidad maxima alcanzada en BST");
            return null;
        }

        // Si el valor es menor, ir a la izquierda
        if (value < currentNode.nodeValue)
        {
            // Si no hay hijo izquierdo, esta es la posicion
            if (currentNode.leftChild == null)
            {
                return currentNode;
            }
            // Si hay hijo izquierdo, continuar la busqueda recursivamente
            return FindInsertPosition(currentNode.leftChild, value, depth + 1);
        }
        // Si el valor es mayor, ir a la derecha
        else
        {
            // Si no hay hijo derecho, esta es la posicion
            if (currentNode.rightChild == null)
            {
                return currentNode;
            }
            // Si hay hijo derecho, continuar la busqueda recursivamente
            return FindInsertPosition(currentNode.rightChild, value, depth + 1);
        }
    }

    // ============================================================
    // CALCULO DE POSICIONES 3D
    // ============================================================

    // Calcula las posiciones 3D de todos los nodos en el espacio
    // Usa algoritmo IN-ORDER (como USFCA visualization) para distribucion uniforme
    private void CalculateNodePositions()
    {
        DebugLog("📐 Calculando posiciones 3D con algoritmo IN-ORDER...");

        // PASO 1: Asignar indices in-order a todos los nodos
        int inOrderIndex = 0;
        AssignInOrderIndices(rootNode, ref inOrderIndex);
        
        // PASO 2: Calcular el ancho total necesario
        int totalNodes = inOrderIndex; // Total de nodos en el arbol
        float totalWidth = totalNodes * baseConnectionDistance;
        
        // PASO 3: Calcular posiciones basadas en indice in-order y profundidad
        CalculateNodePositionsByInOrder(rootNode, totalWidth);
        
        DebugLog($"✅ Posiciones calculadas ({totalNodes} nodos, ancho total: {totalWidth:F2}m)");
    }

    // Asigna indices in-order a cada nodo (recorrido izquierda-raiz-derecha)
    // Este indice determina la posicion horizontal del nodo
    private void AssignInOrderIndices(BSTNode node, ref int currentIndex)
    {
        if (node == null) return;
        
        // 1. Procesar subarbol izquierdo primero
        AssignInOrderIndices(node.leftChild, ref currentIndex);
        
        // 2. Asignar indice al nodo actual
        node.gameObject.name = $"BSTNode_{node.nodeValue}_InOrder{currentIndex}";
        currentIndex++;
        
        // 3. Procesar subarbol derecho
        AssignInOrderIndices(node.rightChild, ref currentIndex);
    }

    // Calcula posiciones finales basadas en indice in-order y profundidad
    // HORIZONTAL: Basado en indice in-order (distribucion uniforme)
    // VERTICAL: Basado en profundidad del nodo
    private void CalculateNodePositionsByInOrder(BSTNode node, float totalWidth)
    {
        if (node == null) return;
        
        // Extraer indice in-order del nombre del GameObject
        string nodeName = node.gameObject.name;
        int inOrderIndex = ExtractInOrderIndex(nodeName);
        
        // Calcular posicion horizontal basada en indice in-order
        // Centrar el arbol: restar la mitad del ancho total
        float horizontalPosition = (inOrderIndex * baseConnectionDistance) - (totalWidth / 2f);
        
        // Calcular posicion vertical basada en profundidad
        float verticalPosition = treeRootPosition.y - (node.treeDepth * baseConnectionDistance);
        
        // Asignar posicion final
        node.targetPosition = new Vector3(
            treeRootPosition.x + horizontalPosition,
            verticalPosition,
            treeRootPosition.z
        );
        
        DebugLog($"📍 Nodo {node.nodeValue} (in-order: {inOrderIndex}, depth: {node.treeDepth}) " +
                 $"→ posicion: {node.targetPosition}");
        
        // Procesar hijos recursivamente
        CalculateNodePositionsByInOrder(node.leftChild, totalWidth);
        CalculateNodePositionsByInOrder(node.rightChild, totalWidth);
    }

    // Extrae el indice in-order del nombre del GameObject
    // Formato esperado: "BSTNode_50_InOrder3"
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
        
        Debug.LogWarning($"⚠️ No se pudo extraer indice in-order de: {nodeName}");
        return 0;
    }

    // OBSOLETO: Metodo antiguo de calculo recursivo
    // Mantenido por compatibilidad, pero ya no se usa
    private void CalculateNodePositionRecursive(BSTNode node, Vector3 parentPosition, float horizontalOffset)
    {
        if (node == null) return;

        // Calcular posicion del hijo izquierdo
        if (node.leftChild != null)
        {
            Vector3 leftPosition = parentPosition + new Vector3(-horizontalOffset, -verticalSpacing, 0);
            node.leftChild.targetPosition = leftPosition;
            
            DebugLog($"📍 Nodo {node.leftChild.nodeValue} posicion: {leftPosition}");
            
            // Recursion con offset reducido (los nodos mas profundos estan mas juntos)
            CalculateNodePositionRecursive(node.leftChild, leftPosition, horizontalOffset / 2f);
        }

        // Calcular posicion del hijo derecho
        if (node.rightChild != null)
        {
            Vector3 rightPosition = parentPosition + new Vector3(horizontalOffset, -verticalSpacing, 0);
            node.rightChild.targetPosition = rightPosition;
            
            DebugLog($"📍 Nodo {node.rightChild.nodeValue} posicion: {rightPosition}");
            
            // Recursion con offset reducido
            CalculateNodePositionRecursive(node.rightChild, rightPosition, horizontalOffset / 2f);
        }
    }

    // ============================================================
    // SISTEMA DE ESPACIADO DINAMICO (OBSOLETO - Ahora usa IN-ORDER)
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
        
        // DISTANCIA: Crecimiento logaritmico suave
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
        
        // ANGULO: Division mas suave usando raiz cuadrada en lugar de exponencial
        // Formula: baseAngle / sqrt(levelsFromMax + 1)
        //
        // Ejemplos con baseAngle = 30°:
        // levelsFromMax = 0: 30° / sqrt(1) = 30.0°
        // levelsFromMax = 1: 30° / sqrt(2) = 21.2°
        // levelsFromMax = 2: 30° / sqrt(3) = 17.3°
        // levelsFromMax = 3: 30° / sqrt(4) = 15.0°
        // levelsFromMax = 4: 30° / sqrt(5) = 13.4°
        //
        // RESULTADO: Angulos decrecen gradualmente, manteniendose visibles
        
        float angleDivisor = Mathf.Sqrt(levelsFromMax + 1);
        float angle = baseConnectionAngle / angleDivisor;
        
        // Aplicar limite minimo al angulo
        if (angle < minimumAngle)
        {
            angle = minimumAngle;
            DebugLog($"⚠️ Angulo limitado a minimo: {minimumAngle}°");
        }
        
        DebugLog($"🔢 Nivel {nodeDepth} → {nodeDepth + 1} (faltan {levelsFromMax} hasta max {maxDepth}): " +
                 $"distancia={distance:F3}m (base × {distanceMultiplier:F2}), " +
                 $"angulo={angle:F2}° (base ÷ {angleDivisor:F2})");
        
        return (distance, angle);
    }

    // Recalcula TODAS las posiciones usando algoritmo IN-ORDER
    // Se llama cuando se detecta un nuevo nivel o se coloca un nodo
    private void RecalculateAllNodePositions()
    {
        DebugLog("🔄 Recalculando TODAS las posiciones con algoritmo IN-ORDER...");

        // Simplemente llamar al metodo principal de calculo
        // que ya implementa el algoritmo in-order correcto
        CalculateNodePositions();
    }

    // OBSOLETO: Metodo antiguo de recalculo recursivo
    // Ahora se usa el algoritmo in-order para todo
    private void RecalculateNodePositionRecursive(BSTNode node, Vector3 parentPosition, int maxDepth)
    {
        if (node == null) return;

        // Obtener parametros dinamicos para este nivel
        var (distance, angle) = CalculateConnectionParameters(node.treeDepth, maxDepth);

        // Convertir angulo a radianes
        float angleRad = angle * Mathf.Deg2Rad;

        // Calcular offset usando trigonometria
        // X = distancia * cos(angulo)  →  componente horizontal
        // Y = -distancia * sin(angulo) →  componente vertical (negativo = hacia abajo)
        float horizontalOffset = distance * Mathf.Cos(angleRad);
        float verticalOffset = -distance * Mathf.Sin(angleRad);

        // Calcular posicion del hijo izquierdo
        if (node.leftChild != null)
        {
            // Izquierda: offset negativo en X
            Vector3 leftPosition = parentPosition + new Vector3(-horizontalOffset, verticalOffset, 0);
            node.leftChild.targetPosition = leftPosition;
            
            DebugLog($"📍 Nodo {node.leftChild.nodeValue} (izq de {node.nodeValue}): " +
                     $"pos={leftPosition}, dist={distance:F2}m, angulo={angle:F1}°");
            
            // Recursion para hijos del hijo izquierdo
            RecalculateNodePositionRecursive(node.leftChild, leftPosition, maxDepth);
        }

        // Calcular posicion del hijo derecho
        if (node.rightChild != null)
        {
            // Derecha: offset positivo en X
            Vector3 rightPosition = parentPosition + new Vector3(horizontalOffset, verticalOffset, 0);
            node.rightChild.targetPosition = rightPosition;
            
            DebugLog($"📍 Nodo {node.rightChild.nodeValue} (der de {node.nodeValue}): " +
                     $"pos={rightPosition}, dist={distance:F2}m, angulo={angle:F1}°");
            
            // Recursion para hijos del hijo derecho
            RecalculateNodePositionRecursive(node.rightChild, rightPosition, maxDepth);
        }
    }

    // Actualiza las conexiones, nodos visuales y PlacementZones cuando se agrega un nuevo nivel
    private void UpdateTreeLayoutForNewLevel(int newMaxDepth)
    {
        DebugLog($"🆕 Actualizando layout del arbol para nivel {newMaxDepth}");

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

        // PASO 4: Actualizar PlacementZones (normales e hipoteticas)
        int updatedZones = 0;
        int updatedHypotheticalZones = 0;
        
        foreach (PlacementZone zone in allPlacementZones)
        {
            if (zone == null) continue;

            // Actualizar zonas normales (con nodo asociado)
            if (zone.associatedNode != null)
            {
                zone.transform.position = zone.associatedNode.targetPosition;
                updatedZones++;
            }
            // Actualizar zonas hipoteticas (sin nodo, pero con padre)
            else if (zone.IsHypotheticalZone() && zone.GetParentNodeForValidation() != null)
            {
                BSTNode parentNode = zone.GetParentNodeForValidation();
                bool isLeft = zone.IsLeftChildZone();
                
                // Calcular posicion hipotetica usando sistema dinamico
                Vector3 hypotheticalPosition = CalculateHypotheticalChildPosition(parentNode, isLeft, newMaxDepth);
                zone.transform.position = hypotheticalPosition;
                
                updatedHypotheticalZones++;
                DebugLog($"   🔄 Zona hipotetica actualizada: {zone.gameObject.name} → {hypotheticalPosition}");
            }
        }
        
        DebugLog($"   ✅ {updatedZones} PlacementZones normales actualizadas");
        DebugLog($"   ✅ {updatedHypotheticalZones} PlacementZones hipoteticas actualizadas");

        DebugLog($"🎉 Layout actualizado completamente para nivel {newMaxDepth}");
    }

    // Calcula la posicion donde deberia estar un hijo hipotetico
    // Usa el mismo sistema dinamico de conexiones (distancia + angulo)
    // Calcula posicion hipotetica usando IN-ORDER spacing algorithm
    // Predice donde estaria un nodo hijo si se agregara al arbol
    private Vector3 CalculateHypotheticalChildPosition(BSTNode parentNode, bool isLeftChild, int maxDepth)
    {
        // ESTRATEGIA: Simular como se veria el arbol si agregáramos este hijo hipotetico
        // y calcular su posicion usando el mismo algoritmo IN-ORDER que los nodos reales
        
        // PASO 1: Contar cuantos nodos existirian a la IZQUIERDA de este hijo hipotetico
        int nodesOnLeft = CountNodesInRange(rootNode, int.MinValue, GetHypotheticalValue(parentNode, isLeftChild));
        
        // PASO 2: El indice in-order de este hijo hipotetico seria igual al numero de nodos a su izquierda
        int hypotheticalInOrderIndex = nodesOnLeft;
        
        // PASO 3: Calcular total de nodos incluyendo el hipotetico
        int totalNodesWithHypothetical = allNodes.Count + 1;
        float totalWidth = totalNodesWithHypothetical * baseConnectionDistance;
        
        // PASO 4: Calcular posicion horizontal basada en indice in-order
        float horizontalPosition = (hypotheticalInOrderIndex * baseConnectionDistance) - (totalWidth / 2f);
        
        // PASO 5: Calcular posicion vertical basada en profundidad
        int childDepth = parentNode.treeDepth + 1;
        float verticalPosition = treeRootPosition.y - (childDepth * baseConnectionDistance);
        
        Vector3 hypotheticalPosition = new Vector3(
            treeRootPosition.x + horizontalPosition,
            verticalPosition,
            treeRootPosition.z
        );
        
        DebugLog($"🔮 Hijo hipotetico {(isLeftChild ? "IZQ" : "DER")} de {parentNode.nodeValue}: " +
                 $"valor={GetHypotheticalValue(parentNode, isLeftChild)}, inOrder={hypotheticalInOrderIndex}, pos={hypotheticalPosition}");
        
        return hypotheticalPosition;
    }
    
    // Determina que valor tendria un hijo hipotetico basado en reglas BST
    // Esto es necesario para calcular su indice in-order correcto
    private int GetHypotheticalValue(BSTNode parentNode, bool isLeftChild)
    {
        // El valor real del hijo hipotetico lo decide el jugador, pero para posicionamiento
        // necesitamos un valor de referencia que respete las reglas BST:
        // - Hijo izquierdo: menor que padre
        // - Hijo derecho: mayor que padre
        
        if (isLeftChild)
        {
            // Buscar el mayor valor que puede tener (menor que padre)
            // En la practica, podria ser cualquier valor < parentNode.nodeValue
            // Usamos (parentNode.nodeValue - 1) como referencia
            return parentNode.nodeValue - 1;
        }
        else
        {
            // Buscar el menor valor que puede tener (mayor que padre)
            // En la practica, podria ser cualquier valor > parentNode.nodeValue
            // Usamos (parentNode.nodeValue + 1) como referencia
            return parentNode.nodeValue + 1;
        }
    }
    
    // Cuenta cuantos nodos del arbol tienen valores en un rango especifico
    // Usado para determinar el indice in-order de un nodo hipotetico
    private int CountNodesInRange(BSTNode node, int minValue, int maxValue)
    {
        if (node == null) return 0;
        
        int count = 0;
        
        // Si el nodo actual esta en el rango, contarlo
        if (node.nodeValue >= minValue && node.nodeValue < maxValue)
        {
            count = 1;
        }
        
        // Recursion en subarbol izquierdo (todos los valores menores)
        count += CountNodesInRange(node.leftChild, minValue, maxValue);
        
        // Recursion en subarbol derecho (todos los valores mayores)
        count += CountNodesInRange(node.rightChild, minValue, maxValue);
        
        return count;
    }

    // ============================================================
    // CREACION DE PLACEMENT ZONES (FASE 3)
    // ============================================================

    // Crea PlacementZones en todas las posiciones donde deben colocarse los nodos
    // Cada nodo tendra una zona de colocacion visible para el jugador
    // ============================================================
    // CREACION DE PLACEMENTZONES (FASE 5 - DINAMICAS)
    // ============================================================

    // Crea solo la PlacementZone inicial (la de la raiz del arbol)
    // Las demas zonas se crearan dinamicamente cuando se coloque cada nodo
    private void CreateInitialPlacementZone()
    {
        DebugLog("🎯 FASE 5: Creando PlacementZone inicial (solo raiz)...");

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
        
        // Asignar padre si se especifico, sino buscar el padre estandar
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
        
        // CONFIGURACION GLOBAL: Aplicar escala y radio de deteccion
        zoneObject.transform.localScale = globalPlacementZoneScale;
        zone.detectionRadius = globalDetectionRadius;
        
        // Inicializar la zona con el nodo asociado
        zone.Initialize(node);

        // Añadir a la lista
        allPlacementZones.Add(zone);

        DebugLog($"   ✅ PlacementZone creada para nodo {node.nodeValue} en {node.targetPosition}");
    }

    // Crea PlacementZones para los hijos de un nodo (izquierdo y derecho)
    // Se llama cuando un nodo padre es colocado correctamente
    // 
    // MODIFICACION PEDAGOGICA: Ahora crea AMBAS zonas (izquierda y derecha) aunque
    // el hijo no exista en la lista de valores, para que el usuario deba pensar
    // en la regla BST en lugar de solo colocar el nodo en la unica zona visible
    private void CreatePlacementZonesForChildren(BSTNode parentNode)
    {
        if (parentNode == null) return;

        DebugLog($"🎯 FASE 5: Creando PlacementZones para hijos de nodo {parentNode.nodeValue}");

        int zonesCreated = 0;
        
        // Usar sistema dinamico para calcular posiciones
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
            DebugLog($"   ➡️ Zona IZQUIERDA creada en {leftPosition} (hijo hipotetico)");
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
            DebugLog($"   ➡️ Zona DERECHA creada en {rightPosition} (hijo hipotetico)");
        }

        DebugLog($"✅ {zonesCreated} PlacementZone(s) creada(s) para hijos de {parentNode.nodeValue}");
    }

    // Crea una PlacementZone en una posicion especifica
    // Esta zona estara asociada al nodo hijo real (si existe) o sera una zona "hipotetica"
    // que validara correctamente segun las reglas BST
    private void CreatePlacementZoneAtPosition(Vector3 position, BSTNode parentNode, bool isLeftChild)
    {
        // Determinar el nodo hijo asociado (puede ser null si no existe en la lista)
        BSTNode childNode = isLeftChild ? parentNode.leftChild : parentNode.rightChild;

        // Crear GameObject para la zona
        string zoneName = childNode != null 
            ? $"PlacementZone_{childNode.nodeValue}" 
            : $"PlacementZone_Hypothetical_{parentNode.nodeValue}_{(isLeftChild ? "L" : "R")}";
        
        GameObject zoneObject = new GameObject(zoneName);
        
        // Buscar el padre estandar
        GameObject zonesParent = GameObject.Find("PlacementZones");
        if (zonesParent != null)
        {
            zoneObject.transform.SetParent(zonesParent.transform);
        }

        zoneObject.transform.position = position;

        // Añadir componente PlacementZone
        PlacementZone zone = zoneObject.AddComponent<PlacementZone>();
        
        // CONFIGURACION GLOBAL: Aplicar escala y radio de deteccion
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
            // Zona hipotetica: necesitamos crear un metodo especial de inicializacion
            // que acepte el padre y la direccion para validar correctamente
            zone.InitializeHypothetical(parentNode, isLeftChild);
        }

        // Añadir a la lista
        allPlacementZones.Add(zone);

        DebugLog($"   ✅ PlacementZone creada en {position}");
    }

    // Destruye las PlacementZones hipoteticas del nodo padre
    // Se llama cuando un nodo hijo es colocado correctamente
    private void DestroyHypotheticalZonesOfParent(BSTNode childNode)
    {
        // Si el nodo no tiene padre (es raiz), no hay nada que hacer
        if (childNode.parentNode == null) return;

        BSTNode parentNode = childNode.parentNode;
        
        // Determinar que tipo de hijo es (izquierdo o derecho)
        bool isLeftChild = (parentNode.leftChild == childNode);
        bool isRightChild = (parentNode.rightChild == childNode);

        DebugLog($"🧹 Limpiando SOLO la zona hipotetica especifica del padre {parentNode.nodeValue}");
        DebugLog($"   Nodo hijo colocado: {childNode.nodeValue} ({(isLeftChild ? "IZQUIERDA" : "DERECHA")})");

        // Buscar y destruir SOLO la zona hipotetica donde se coloco el hijo
        List<PlacementZone> zonesToRemove = new List<PlacementZone>();

        foreach (PlacementZone zone in allPlacementZones)
        {
            // Verificar si es zona hipotetica del padre
            if (zone.IsHypotheticalZone() && zone.GetParentNodeForValidation() == parentNode)
            {
                // CRITICO: Solo destruir la zona que corresponde al hijo que acabamos de colocar
                bool zoneIsLeftChild = zone.IsLeftChildZone();
                
                // Si el hijo colocado es izquierdo, destruir solo la zona izquierda
                // Si el hijo colocado es derecho, destruir solo la zona derecha
                if ((isLeftChild && zoneIsLeftChild) || (isRightChild && !zoneIsLeftChild))
                {
                    zonesToRemove.Add(zone);
                    string sideName = zoneIsLeftChild ? "IZQUIERDA" : "DERECHA";
                    DebugLog($"   🗑️ Destruyendo zona hipotetica {sideName}: {zone.gameObject.name}");
                }
                else
                {
                    // La zona del hermano (sibling) debe permanecer
                    string sideName = zoneIsLeftChild ? "IZQUIERDA" : "DERECHA";
                    DebugLog($"   ✅ Manteniendo zona hipotetica {sideName}: {zone.gameObject.name} (hermano no colocado aun)");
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
            DebugLog($"✅ {zonesToRemove.Count} zona(s) hipotetica(s) destruida(s) del padre {parentNode.nodeValue}");
        }
        else
        {
            DebugLog($"⚠️ No se encontraron zonas hipoteticas para destruir (esto puede ser normal)");
        }
    }

    // Destruye TODAS las PlacementZones hipoteticas restantes
    // una vez que se han colocado todos los nodos del ejercicio
    private void DestroyAllHypotheticalZones()
    {
        DebugLog($"🧹 Limpiando TODAS las zonas hipoteticas restantes");

        // Buscar todas las zonas hipoteticas
        List<PlacementZone> zonesToRemove = new List<PlacementZone>();

        foreach (PlacementZone zone in allPlacementZones)
        {
            // Verificar si es zona hipotetica
            if (zone != null && zone.IsHypotheticalZone())
            {
                zonesToRemove.Add(zone);
                DebugLog($"   🗑️ Marcando para destruir zona hipotetica: {zone.gameObject.name}");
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
            DebugLog($"✅ COMPLETADO: {zonesToRemove.Count} zona(s) hipotetica(s) destruida(s)");
        }
        else
        {
            DebugLog($"ℹ️ No hay zonas hipoteticas para destruir");
        }
    }

    // ORIGINAL - OBSOLETO: Crea PlacementZones para TODOS los nodos
    // NOTA: Este metodo ya NO se usa en FASE 5, lo dejamos comentado por si necesitas revertir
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
    // GESTION DE SPAWN (FASE 4)
    // ============================================================

    // Prepara la cola de nodos que deben spawnearse
    // Ahora instancia el primer nodo automaticamente
    private void PrepareSpawnQueue()
    {
        DebugLog("📦 Preparando cola de spawn...");

        // Añadir todos los nodos a la cola en el orden de insercion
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

        // Instanciar el prefab
        GameObject nodeInstance = Instantiate(nodePrefab, spawnPosition, Quaternion.identity);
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
    /// </summary>
    /// <param name="placedNode">El nodo que fue colocado correctamente</param>
    public void OnNodePlacedCorrectly(BSTNode placedNode)
    {
        DebugLog($"🎉 ¡Nodo {placedNode.nodeValue} colocado correctamente!");

        // Marcar el nodo como colocado
        placedNode.MarkAsPlaced();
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
        DebugLog($"🔄 Actualizando altura del árbol: {treeRootPosition.y:F2}m → {newHeight:F2}m (Δ{deltaHeight:+F2;-F2}m)");

        // PASO 1: Actualizar posición raíz del árbol
        treeRootPosition.y = newHeight;

        // PASO 2: Actualizar targetPosition de todos los nodos
        foreach (BSTNode node in allNodes)
        {
            if (node != null)
            {
                Vector3 newTargetPos = node.targetPosition;
                newTargetPos.y += deltaHeight;
                node.targetPosition = newTargetPos;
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
        // los mantiene sincronizados automaticamente con las posiciones de los nodos

        DebugLog($"✅ Altura del arbol actualizada correctamente");
    }

    // ============================================================
    // SISTEMA DE CONEXIONES VISUALES (LineRenderers)
    // ============================================================

    // Crea una conexion visual (LineRenderer) entre un nodo hijo y su padre
    // Esta funcion se llama automaticamente cuando un nodo es colocado correctamente
    // Metodo ahora publico para permitir acceso desde Exercise classes
    public void CreateConnectionToParent(BSTNode childNode)
    {
        // Solo crear conexion si el nodo tiene un padre
        if (childNode.parentNode == null)
        {
            DebugLog($"ℹ️ Nodo {childNode.nodeValue} es la raiz, no necesita conexion");
            return;
        }

        // Determinar si es hijo izquierdo o derecho
        bool isLeftChild = (childNode.parentNode.leftChild == childNode);
        
        DebugLog($"🔗 Creando conexion {(isLeftChild ? "izquierda" : "derecha")} entre {childNode.parentNode.nodeValue} → {childNode.nodeValue}");

        // Crear el GameObject para la conexion
        GameObject connectionObj = new GameObject($"Connection_{childNode.parentNode.nodeValue}_to_{childNode.nodeValue}");
        connectionObj.transform.SetParent(transform); // Hacerlo hijo del TreeManager

        // Añadir el componente NodeConnectionRenderer
        NodeConnectionRenderer connection = connectionObj.AddComponent<NodeConnectionRenderer>();
        
        // Inicializar la conexion con todas las propiedades configuradas
        connection.Initialize(
            childNode.parentNode,      // Nodo padre (BSTNode)
            childNode,                 // Nodo hijo (BSTNode)
            isLeftChild,               // ¿Es hijo izquierdo? (bool)
            leftConnectionColor,       // Color para conexiones izquierdas
            rightConnectionColor,      // Color para conexiones derechas
            lineWidth,                 // Grosor de la linea
            enableLineEmission,        // ¿Habilitar emision de luz?
            emissionIntensity          // Intensidad de la emision
        );

        // Guardar la conexion en la lista
        allConnections.Add(connection);

        DebugLog($"✅ Conexion creada. Total de conexiones: {allConnections.Count}");
    }

    // Destruye todas las conexiones visuales
    // Util para limpiar antes de reiniciar el arbol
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

    // Actualiza los colores de todas las conexiones existentes
    // Util cuando se cambian los colores en el Inspector durante runtime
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

    // Actualiza el grosor de todas las conexiones existentes
    // Util cuando se cambia el grosor en el Inspector durante runtime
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

    // Actualiza la emision de luz de todas las conexiones existentes
    // Util cuando se cambia la emision en el Inspector durante runtime
    public void UpdateAllEmissions()
    {
        DebugLog($"💡 Actualizando emision de {allConnections.Count} conexiones...");

        foreach (NodeConnectionRenderer connection in allConnections)
        {
            if (connection != null)
            {
                connection.UpdateEmission(enableLineEmission, emissionIntensity);
            }
        }

        DebugLog($"✅ Emision actualizada: {(enableLineEmission ? "ON" : "OFF")}, Intensidad: {emissionIntensity:F2}");
    }

    // Actualiza todas las propiedades visuales de las conexiones (colores, grosor, emision)
    // Metodo conveniente que llama a todos los metodos de actualizacion
    public void UpdateAllConnectionProperties()
    {
        DebugLog($"🔄 Actualizando todas las propiedades de {allConnections.Count} conexiones...");
        
        UpdateAllConnectionColors();
        UpdateAllLineWidths();
        UpdateAllEmissions();
        
        DebugLog("✅ Todas las propiedades actualizadas");
    }

    // Dibuja gizmos en la vista de Scene para visualizar el arbol
    // Veras esferas y lineas en el editor mostrando la estructura
    void OnDrawGizmos()
    {
        if (!Application.isPlaying || allNodes == null || allNodes.Count == 0)
            return;

        // Dibujar esferas en las posiciones target de cada nodo
        foreach (BSTNode node in allNodes)
        {
            // Color segun si esta colocado o no
            Gizmos.color = node.isPlaced ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(node.targetPosition, 0.1f);

            // Dibujar lineas hacia los hijos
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
