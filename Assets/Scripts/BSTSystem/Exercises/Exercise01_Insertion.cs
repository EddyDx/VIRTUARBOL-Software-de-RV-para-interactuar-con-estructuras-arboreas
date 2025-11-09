using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BSTSystem.Exercises
{
    // Ejercicio Tipo 1: Insercion Basica en BST
    // El usuario recibe nodos uno por uno y debe colocarlos siguiendo las reglas BST
    // - Valores menores van a la izquierda
    // - Valores mayores van a la derecha
    //
    // Arbol resultante con valores por defecto {50, 30, 70, 20, 40, 60, 80}:
    //          50
    //         /  \
    //       30    70
    //      / \    / \
    //    20  40 60  80
    public class Exercise01_Insertion : ExerciseBase
    {
        [Header("Configuracion de Insercion")]
        [Tooltip("Valores de nodos a insertar (en orden de presentacion)")]
        public int[] nodesToInsert = { 50, 30, 70, 20, 40, 60, 80 };
        
        [Tooltip("Posicion donde spawnean los nodos (punto de origen)")]
        public Transform spawnPoint;
        
        [Tooltip("Prefab del nodo BST")]
        public GameObject nodePrefab;
        
        [Tooltip("Prefab de la PlacementZone")]
        public GameObject placementZonePrefab;
        
        [Header("Configuracion Espacial")]
        [Tooltip("Distancia base entre nodos (ajustada dinamicamente por nivel)")]
        public float baseConnectionDistance = 0.65f;
        
        [Tooltip("Angulo base de apertura (grados)")]
        public float baseConnectionAngle = 30f;
        
        [Tooltip("Posicion de la raiz del arbol en el mundo")]
        public Vector3 treeRootPosition = new Vector3(0f, 1.5f, 2f);
        
        [Header("Validacion")]
        [Tooltip("Tiempo de espera antes de respawnear nodo (si hay error)")]
        public float errorRespawnDelay = 0.05f;
        
        [Tooltip("Radio de deteccion global para PlacementZones (metros)")]
        public float globalDetectionRadius = 0.3f;
        
        // Estado interno
        private Queue<BSTNode> nodesToSpawn;
        private BSTNode currentSpawnedNode;
        private int totalNodesToPlace;
        private bool currentNodeWasCounted = false; // Flag para evitar contar duplicados
        
        // Configura el ejercicio antes de comenzar
        protected override void SetupExercise()
        {
            DebugLog("🔧 Configurando Ejercicio Tipo 1: Insercion Basica...");
            
            if (!ValidateReferences())
            {
                FailExercise("Referencias faltantes (spawnPoint, nodePrefab, placementZonePrefab)");
                return;
            }
            
            // Validar secuencia de valores
            if (nodesToInsert == null || nodesToInsert.Length == 0)
            {
                DebugLog("⚠️ No se definieron valores, usando secuencia por defecto");
                nodesToInsert = new int[] { 50, 30, 70, 20, 40, 60, 80 };
            }
            
            totalNodesToPlace = nodesToInsert.Length;
            DebugLog($"📊 Total de nodos a colocar: {totalNodesToPlace}");
            
            // Construir árbol BST (estructura lógica)
            BuildBSTStructure();
            
            // Generar PlacementZones visuales
            GeneratePlacementZones();
            
            // Inicializar cola de spawneo
            nodesToSpawn = new Queue<BSTNode>();
            foreach (var node in treeManager.allNodes)
            {
                nodesToSpawn.Enqueue(node);
            }
            
            DebugLog("✅ Ejercicio configurado correctamente");
        }
        
        /// <summary>
        /// Start: Comenzar el ejercicio.
        /// </summary>
        protected override void StartExercise()
        {
            DebugLog("🎬 Iniciando Ejercicio Tipo 1...");
            
            // Spawnear primer nodo
            SpawnNextNode();
        }
        
        /// <summary>
        /// Update: Actualizar ejercicio cada frame.
        /// </summary>
        protected override void UpdateExercise()
        {
            // Verificar si el nodo actual fue colocado correctamente
            if (currentSpawnedNode != null && currentSpawnedNode.isPlaced && !currentNodeWasCounted)
            {
                // Marcar como contado
                currentNodeWasCounted = true;
                
                // Incrementar contador
                IncrementNodesPlaced();
                
                // Crear conexión visual si tiene padre
                if (currentSpawnedNode.parentNode != null)
                {
                    treeManager.CreateConnectionToParent(currentSpawnedNode);
                }
                
                // Spawnear siguiente nodo
                SpawnNextNode();
            }
        }
        
        /// <summary>
        /// IsComplete: Verificar si el ejercicio está completo.
        /// </summary>
        protected override bool IsExerciseComplete()
        {
            // Ejercicio completo si se colocaron todos los nodos
            return nodesPlacedCount >= totalNodesToPlace;
        }
        
        // ============================================================
        // CONSTRUCCIÓN DEL ÁRBOL BST
        // ============================================================
        
        /// <summary>
        /// Construir la estructura lógica del árbol BST.
        /// Crea objetos BSTNode con sus relaciones padre-hijo.
        /// </summary>
        private void BuildBSTStructure()
        {
            DebugLog("🌳 Construyendo estructura BST...");
            
            // Limpiar árbol anterior si existe
            treeManager.ClearTree();
            
            // Insertar nodos uno por uno siguiendo reglas BST
            foreach (int value in nodesToInsert)
            {
                treeManager.InsertNode(value);
            }
            
            DebugLog($"✅ Árbol BST construido: {treeManager.allNodes.Count} nodos creados");
            
            // Calcular posiciones espaciales de cada nodo
            treeManager.CalculateAllNodePositions(treeRootPosition);
            
            DebugLog("✅ Posiciones espaciales calculadas");
        }
        
        // Generar PlacementZones visuales para cada nodo del arbol
        private void GeneratePlacementZones()
        {
            DebugLog("📍 Generando PlacementZones...");
            
            foreach (var node in treeManager.allNodes)
            {
                // Crear PlacementZone en la posicion calculada
                GameObject zoneObj = Instantiate(
                    placementZonePrefab,
                    node.targetPosition,
                    Quaternion.identity
                );
                
                PlacementZone zone = zoneObj.GetComponent<PlacementZone>();
                
                if (zone != null)
                {
                    // Configurar zona
                    zone.Initialize(node);
                    zone.detectionRadius = globalDetectionRadius;
                    
                    // Agregar a lista del manager
                    treeManager.allPlacementZones.Add(zone);
                }
                else
                {
                    Debug.LogError($"❌ PlacementZone prefab no tiene componente PlacementZone!");
                }
            }
            
            DebugLog($"✅ {treeManager.allPlacementZones.Count} PlacementZones creadas");
        }
        
        // ============================================================
        // SPAWNEO DE NODOS
        // ============================================================
        
        // Spawnear el siguiente nodo de la cola
        private void SpawnNextNode()
        {
            // Verificar si hay nodos pendientes
            if (nodesToSpawn.Count == 0)
            {
                DebugLog("✅ No hay mas nodos por spawnear");
                currentSpawnedNode = null;
                return;
            }
            
            // Sacar siguiente nodo de la cola
            BSTNode nodeToSpawn = nodesToSpawn.Dequeue();
            
            DebugLog($"📦 Spawneando nodo con valor: {nodeToSpawn.nodeValue}");
            
            // Instanciar GameObject del nodo
            GameObject nodeObj = Instantiate(
                nodePrefab,
                spawnPoint.position,
                Quaternion.identity
            );
            
            // Vincular GameObject con BSTNode
            BSTNodeVisual nodeVisual = nodeObj.GetComponent<BSTNodeVisual>();
            
            if (nodeVisual != null)
            {
                nodeVisual.Initialize(nodeToSpawn);
                nodeToSpawn.visualTransform = nodeObj.transform;
            }
            else
            {
                Debug.LogError($"❌ Node prefab no tiene componente BSTNodeVisual!");
            }
            
            // Establecer como nodo actual
            currentSpawnedNode = nodeToSpawn;
            
            // Resetear flag de conteo para este nuevo nodo
            currentNodeWasCounted = false;
        }
        
        // ============================================================
        // OVERRIDE DE METODOS VIRTUALES
        // ============================================================
        
        // Override: Obtener progreso actual (0-1)
        public override float GetProgressPercentage()
        {
            if (totalNodesToPlace == 0)
                return 0f;
            
            return (float)nodesPlacedCount / totalNodesToPlace;
        }
        
        // Override: Completar ejercicio
        protected override void CompleteExercise()
        {
            base.CompleteExercise();
            
            DebugLog($"🎯 Arbol BST completo:");
            if (nodesToInsert != null && nodesToInsert.Length >= 7)
            {
                DebugLog($"          {nodesToInsert[0]}");
                DebugLog($"         /  \\");
                DebugLog($"       {nodesToInsert[1]}    {nodesToInsert[2]}");
                DebugLog($"      / \\    / \\");
                DebugLog($"    {nodesToInsert[3]}  {nodesToInsert[4]} {nodesToInsert[5]}  {nodesToInsert[6]}");
            }
            
            // Mostrar estadisticas finales
            float accuracy = (totalNodesToPlace / (float)(totalNodesToPlace + errorCount)) * 100f;
            DebugLog($"📊 Precision: {accuracy:F1}% ({errorCount} errores)");
            DebugLog($"⏱️ Tiempo promedio por nodo: {elapsedTime / totalNodesToPlace:F2}s");
        }
        
        // Override: Reiniciar ejercicio
        public override void RestartExercise()
        {
            // Limpiar spawns anteriores
            if (currentSpawnedNode != null && currentSpawnedNode.visualTransform != null)
            {
                Destroy(currentSpawnedNode.visualTransform.gameObject);
            }
            
            // Limpiar PlacementZones
            foreach (var zone in treeManager.allPlacementZones)
            {
                if (zone != null)
                {
                    Destroy(zone.gameObject);
                }
            }
            treeManager.allPlacementZones.Clear();
            
            // Limpiar conexiones
            treeManager.ClearConnections();
            
            // Llamar a base para resetear estadisticas
            base.RestartExercise();
        }
        
        // ============================================================
        // VALIDACION
        // ============================================================
        
        // Validar que todas las referencias requeridas estan asignadas
        private bool ValidateReferences()
        {
            bool valid = true;
            
            if (spawnPoint == null)
            {
                Debug.LogError("❌ Exercise01_Insertion: spawnPoint no esta asignado!");
                valid = false;
            }
            
            if (nodePrefab == null)
            {
                Debug.LogError("❌ Exercise01_Insertion: nodePrefab no esta asignado!");
                valid = false;
            }
            
            if (placementZonePrefab == null)
            {
                Debug.LogError("❌ Exercise01_Insertion: placementZonePrefab no esta asignado!");
                valid = false;
            }
            
            if (treeManager == null)
            {
                Debug.LogError("❌ Exercise01_Insertion: treeManager no esta asignado!");
                valid = false;
            }
            
            return valid;
        }
    }
}
