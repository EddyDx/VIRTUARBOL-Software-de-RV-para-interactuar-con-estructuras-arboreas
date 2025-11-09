using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Este script controla todo el sistema del árbol BST
// Se encarga de generar el árbol, calcular posiciones y gestionar el spawn de nodos
public class BSTTreeManager : MonoBehaviour
{
    // Instancia única del manager para acceso global
    public static BSTTreeManager Instance { get; private set; }

    [Header("Configuración del Árbol BST")]
    [Tooltip("Valores del árbol BST en orden de inserción")]
    public int[] predefinedValues = { 50, 30, 70, 20, 40, 60, 80 };

    [Header("Espaciado entre Nodos")]
    [Tooltip("Separación horizontal entre nodos hermanos (en metros)")]
    public float horizontalSpacing = 0.5f;

    [Tooltip("Separación vertical entre niveles (en metros)")]
    public float verticalSpacing = 0.25f;

    [Header("Posición del Árbol en la Escena")]
    [Tooltip("Posición central donde se ubicará la raíz del árbol")]
    public Vector3 treeRootPosition = new Vector3(0f, 1.5f, 2f);

    [Header("Punto de Spawn de Nodos")]
    [Tooltip("Posición donde aparecerán los nodos nuevos")]
    public Transform spawnPoint;

    [Tooltip("Posición por defecto si no se asigna un spawn point")]
    public Vector3 defaultSpawnPosition = new Vector3(-1f, 1f, 1.5f);

    [Header("Prefabs")]
    [Tooltip("Prefab del nodo BST interactivo")]
    public GameObject nodePrefab;

    [Tooltip("Prefab de la PlacementZone")]
    public GameObject placementZonePrefab;

    private BSTNode rootNode;
    private List<BSTNode> allNodes = new List<BSTNode>();
    private List<PlacementZone> allPlacementZones = new List<PlacementZone>();
    private Queue<BSTNode> nodesToSpawn = new Queue<BSTNode>();
    private BSTNode currentSpawnedNode;
    private int nodesPlacedCount = 0;
    private List<NodeConnectionRenderer> allConnections = new List<NodeConnectionRenderer>();

    [Header("Debug")]
    [Tooltip("Mostrar mensajes detallados en consola")]
    public bool enableDebugLogs = true;

    // Esta función configura el singleton antes que Start
    void Awake()
    {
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

    // Esta función construye el árbol BST completo al inicio
    void Start()
    {
        DebugLog("========================================");
        DebugLog("🌳 INICIANDO CONSTRUCCIÓN DEL ÁRBOL BST");
        DebugLog("========================================");

        if (!ValidateConfiguration())
        {
            Debug.LogError("❌ Error en configuración del BSTTreeManager. Revisa el Inspector.");
            return;
        }

        BuildBSTTree();
        CalculateNodePositions();
        CreatePlacementZones();
        PrepareSpawnQueue();

        DebugLog("========================================");
        DebugLog("✅ ÁRBOL BST CONSTRUIDO EXITOSAMENTE");
        DebugLog($"Total de nodos: {allNodes.Count}");
        DebugLog($"Total de PlacementZones: {allPlacementZones.Count}");
        DebugLog("========================================");
    }

    // Esta función valida que la configuración sea correcta antes de construir
    private bool ValidateConfiguration()
    {
        if (predefinedValues == null || predefinedValues.Length == 0)
        {
            Debug.LogError("❌ No hay valores predefinidos en el array 'predefinedValues'");
            return false;
        }

        if (horizontalSpacing <= 0 || verticalSpacing <= 0)
        {
            Debug.LogError("❌ El espaciado horizontal y vertical debe ser mayor a 0");
            return false;
        }

        if (nodePrefab == null)
        {
            Debug.LogError("❌ No se ha asignado el prefab del nodo BST en el Inspector.");
            return false;
        }

        DebugLog("✅ Configuración validada correctamente");
        return true;
    }

    // Esta función construye el árbol BST insertando los valores predefinidos
    private void BuildBSTTree()
    {
        DebugLog($"🏗️ Construyendo árbol BST con {predefinedValues.Length} valores...");

        for (int i = 0; i < predefinedValues.Length; i++)
        {
            int value = predefinedValues[i];
            
            if (i == 0)
            {
                CreateRootNode(value);
            }
            else
            {
                InsertNodeBST(value);
            }
        }

        DebugLog($"✅ Árbol construido con {allNodes.Count} nodos");
        PrintTreeStructure();
    }

    // Esta función crea el nodo raíz del árbol
    private void CreateRootNode(int value)
    {
        GameObject rootObject = new GameObject($"BSTNode_Root_{value}");
        rootObject.transform.SetParent(this.transform);
        
        rootNode = rootObject.AddComponent<BSTNode>();
        rootNode.InitializeNode(value, 0, null);
        allNodes.Add(rootNode);
        
        DebugLog($"🌱 Nodo RAÍZ creado: {value}");
    }

    // Esta función inserta un nuevo nodo en el árbol siguiendo las reglas BST
    private void InsertNodeBST(int value)
    {
        BSTNode parent = FindInsertPosition(rootNode, value, 0);
        
        if (parent == null)
        {
            Debug.LogError($"❌ Error al insertar nodo {value}: no se encontró posición");
            return;
        }

        GameObject nodeObject = new GameObject($"BSTNode_{value}");
        nodeObject.transform.SetParent(parent.transform);
        
        BSTNode newNode = nodeObject.AddComponent<BSTNode>();
        newNode.InitializeNode(value, parent.treeDepth + 1, parent);
        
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

    // Esta función encuentra la posición donde debe insertarse un nuevo nodo
    private BSTNode FindInsertPosition(BSTNode currentNode, int value, int depth)
    {
        if (depth > 10)
        {
            Debug.LogError("❌ Profundidad máxima alcanzada en BST");
            return null;
        }

        if (value < currentNode.nodeValue)
        {
            if (currentNode.leftChild == null)
            {
                return currentNode;
            }
            return FindInsertPosition(currentNode.leftChild, value, depth + 1);
        }
        else
        {
            if (currentNode.rightChild == null)
            {
                return currentNode;
            }
            return FindInsertPosition(currentNode.rightChild, value, depth + 1);
        }
    }

    // Esta función calcula las posiciones 3D de todos los nodos en el espacio
    private void CalculateNodePositions()
    {
        DebugLog("📐 Calculando posiciones 3D de los nodos...");

        rootNode.targetPosition = treeRootPosition;
        CalculateNodePositionRecursive(rootNode, treeRootPosition, horizontalSpacing * 2);

        DebugLog("✅ Posiciones calculadas");
    }

    // Esta función calcula recursivamente las posiciones de los nodos
    private void CalculateNodePositionRecursive(BSTNode node, Vector3 parentPosition, float horizontalOffset)
    {
        if (node == null) return;

        if (node.leftChild != null)
        {
            Vector3 leftPosition = parentPosition + new Vector3(-horizontalOffset, -verticalSpacing, 0);
            node.leftChild.targetPosition = leftPosition;
            
            DebugLog($"📍 Nodo {node.leftChild.nodeValue} posición: {leftPosition}");
            CalculateNodePositionRecursive(node.leftChild, leftPosition, horizontalOffset / 2f);
        }

        if (node.rightChild != null)
        {
            Vector3 rightPosition = parentPosition + new Vector3(horizontalOffset, -verticalSpacing, 0);
            node.rightChild.targetPosition = rightPosition;
            
            DebugLog($"📍 Nodo {node.rightChild.nodeValue} posición: {rightPosition}");
            CalculateNodePositionRecursive(node.rightChild, rightPosition, horizontalOffset / 2f);
        }
    }

    // Esta función crea las zonas de colocación en todas las posiciones
    private void CreatePlacementZones()
    {
        DebugLog("🎯 Creando PlacementZones...");

        GameObject zonesParent = new GameObject("PlacementZones");
        zonesParent.transform.SetParent(this.transform);

        foreach (BSTNode node in allNodes)
        {
            GameObject zoneObject = new GameObject($"PlacementZone_{node.nodeValue}");
            zoneObject.transform.SetParent(zonesParent.transform);
            zoneObject.transform.position = node.targetPosition;

            PlacementZone zone = zoneObject.AddComponent<PlacementZone>();
            zone.Initialize(node);
            allPlacementZones.Add(zone);

            DebugLog($"   ✅ PlacementZone creada para nodo {node.nodeValue} en {node.targetPosition}");
        }

        DebugLog($"✅ {allPlacementZones.Count} PlacementZones creadas exitosamente");
    }

    // Esta función prepara la cola de nodos que deben spawnearse
    private void PrepareSpawnQueue()
    {
        DebugLog("📦 Preparando cola de spawn...");

        foreach (BSTNode node in allNodes)
        {
            nodesToSpawn.Enqueue(node);
            DebugLog($"   → Nodo {node.nodeValue} añadido a la cola");
        }

        DebugLog($"✅ Cola de spawn lista con {nodesToSpawn.Count} nodos");
        SpawnNextNode();
    }

    // Esta función crea el siguiente nodo de la cola en el punto de spawn
    private void SpawnNextNode()
    {
        if (nodesToSpawn.Count == 0)
        {
            DebugLog("✅ ¡Todos los nodos han sido spawneados!");
            return;
        }

        if (nodePrefab == null)
        {
            Debug.LogError("❌ No se puede spawnear: nodePrefab no está asignado en el Inspector");
            return;
        }

        BSTNode nextNode = nodesToSpawn.Dequeue();
        currentSpawnedNode = nextNode;

        DebugLog($"🎯 Spawneando nodo con valor: {nextNode.nodeValue}");

        Vector3 spawnPosition = GetSpawnPosition();
        GameObject nodeInstance = Instantiate(nodePrefab, spawnPosition, Quaternion.identity);
        nodeInstance.name = $"BSTNodeVisual_{nextNode.nodeValue}";

        BSTNodeVisual visualComponent = nodeInstance.GetComponent<BSTNodeVisual>();
        
        if (visualComponent == null)
        {
            Debug.LogError($"❌ El prefab {nodePrefab.name} no tiene el componente BSTNodeVisual");
            Destroy(nodeInstance);
            return;
        }

        visualComponent.Initialize(nextNode);

        DebugLog($"✅ Nodo {nextNode.nodeValue} spawneado correctamente en {spawnPosition}");
        DebugLog($"📊 Nodos restantes en cola: {nodesToSpawn.Count}");
    }

    // Esta función se llama cuando un nodo es colocado correctamente
    public void OnNodePlacedCorrectly(BSTNode placedNode)
    {
        DebugLog($"🎉 ¡Nodo {placedNode.nodeValue} colocado correctamente!");

        placedNode.MarkAsPlaced();
        nodesPlacedCount++;
        CreateConnectionToParent(placedNode);

        DebugLog($"📊 Progreso: {nodesPlacedCount}/{allNodes.Count} nodos colocados");

        currentSpawnedNode = null;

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

    // Esta función se llama cuando un nodo es colocado incorrectamente
    public void OnNodePlacedIncorrectly(BSTNode incorrectNode)
    {
        DebugLog($"❌ Nodo {incorrectNode.nodeValue} colocado incorrectamente");

        Queue<BSTNode> tempQueue = new Queue<BSTNode>();
        tempQueue.Enqueue(incorrectNode);
        
        while (nodesToSpawn.Count > 0)
        {
            tempQueue.Enqueue(nodesToSpawn.Dequeue());
        }
        
        nodesToSpawn = tempQueue;

        DebugLog($"🔄 Nodo {incorrectNode.nodeValue} re-añadido a la cola");
        currentSpawnedNode = null;
        StartCoroutine(SpawnNodeAfterDelay(0.5f));
    }

    // Esta función espera un momento antes de spawnear el siguiente nodo
    private System.Collections.IEnumerator SpawnNodeAfterDelay(float delay)
    {
        yield return new UnityEngine.WaitForSeconds(delay);
        SpawnNextNode();
    }

    public BSTNode GetRootNode()
    {
        return rootNode;
    }

    public List<BSTNode> GetAllNodes()
    {
        return allNodes;
    }

    public int GetNodeCount()
    {
        return allNodes.Count;
    }

    public Vector3 GetSpawnPosition()
    {
        if (spawnPoint != null)
        {
            return spawnPoint.position;
        }
        return defaultSpawnPosition;
    }

    // Esta función imprime la estructura del árbol en consola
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

    // Esta función muestra logs solo si enableDebugLogs está activado
    private void DebugLog(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[BSTTreeManager] {message}");
        }
    }

    // Esta función crea una conexión visual entre un nodo hijo y su padre
    private void CreateConnectionToParent(BSTNode childNode)
    {
        if (childNode.parentNode == null)
        {
            DebugLog($"ℹ️ Nodo {childNode.nodeValue} es la raíz, no necesita conexión");
            return;
        }

        bool isLeftChild = (childNode.parentNode.leftChild == childNode);
        
        DebugLog($"🔗 Creando conexión {(isLeftChild ? "izquierda" : "derecha")} entre {childNode.parentNode.nodeValue} → {childNode.nodeValue}");

        GameObject connectionObj = new GameObject($"Connection_{childNode.parentNode.nodeValue}_to_{childNode.nodeValue}");
        connectionObj.transform.SetParent(transform);

        NodeConnectionRenderer connection = connectionObj.AddComponent<NodeConnectionRenderer>();
        connection.Initialize(childNode.parentNode, childNode, isLeftChild);
        allConnections.Add(connection);

        DebugLog($"✅ Conexión creada. Total de conexiones: {allConnections.Count}");
    }

    // Esta función destruye todas las conexiones visuales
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

    // Esta función dibuja gizmos en la vista de Scene para visualizar el árbol
    void OnDrawGizmos()
    {
        if (!Application.isPlaying || allNodes == null || allNodes.Count == 0)
            return;

        foreach (BSTNode node in allNodes)
        {
            Gizmos.color = node.isPlaced ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(node.targetPosition, 0.1f);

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

        Vector3 spawnPos = GetSpawnPosition();
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(spawnPos, Vector3.one * 0.2f);
    }
}
