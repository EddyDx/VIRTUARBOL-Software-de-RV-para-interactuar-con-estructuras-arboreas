using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BSTSystem.Exercises
{
    /// <summary>
    /// FASE 2 - TAREA 2.1: Ejercicio Tipo 1 - Inserción Básica en BST.
    /// 
    /// DESCRIPCIÓN:
    /// El usuario recibe nodos pre-generados de uno en uno, y debe colocarlos
    /// en las PlacementZones correctas siguiendo las reglas del BST:
    /// • Valores menores van a la IZQUIERDA
    /// • Valores mayores van a la DERECHA
    /// 
    /// SECUENCIA:
    /// 1. Sistema construye árbol BST mentalmente (sin mostrarlo)
    /// 2. Usuario recibe primer nodo (ej: 50 - raíz)
    /// 3. Usuario coloca nodo en PlacementZone correspondiente
    /// 4. Sistema valida colocación:
    ///    ✅ Correcta → nodo se fija, spawneamos siguiente
    ///    ❌ Incorrecta → nodo respawnea en punto de origen
    /// 5. Repetir hasta colocar todos los nodos
    /// 
    /// VALORES POR DEFECTO:
    /// {50, 30, 70, 20, 40, 60, 80}
    /// 
    /// ÁRBOL RESULTANTE:
    ///          50
    ///         /  \
    ///       30    70
    ///      / \    / \
    ///    20  40 60  80
    /// 
    /// ESTADO ACTUAL:
    /// ✅ IMPLEMENTADO en BSTTreeManager.cs
    /// 🔄 REFACTORIZADO: Código movido a esta clase para modularidad
    /// 
    /// OBJETIVOS DE APRENDIZAJE:
    /// • Entender estructura BST
    /// • Regla izquierda/derecha
    /// • Visualización 3D del árbol
    /// </summary>
    public class Exercise01_Insertion : ExerciseBase
    {
        // ============================================================
        // CONFIGURACIÓN DEL EJERCICIO
        // ============================================================
        
        [Header("Configuración de Inserción")]
        [Tooltip("Valores de nodos a insertar (en orden de presentación)")]
        public int[] nodesToInsert = { 50, 30, 70, 20, 40, 60, 80 };
        
        [Tooltip("Posición donde spawnean los nodos (punto de origen)")]
        public Transform spawnPoint;
        
        [Tooltip("Prefab del nodo BST")]
        public GameObject nodePrefab;
        
        [Tooltip("Prefab de la PlacementZone")]
        public GameObject placementZonePrefab;
        
        [Header("Configuración Espacial")]
        [Tooltip("Distancia base entre nodos (ajustada dinámicamente por nivel)")]
        public float baseConnectionDistance = 0.65f;
        
        [Tooltip("Ángulo base de apertura (grados)")]
        public float baseConnectionAngle = 30f;
        
        [Tooltip("Posición de la raíz del árbol en el mundo")]
        public Vector3 treeRootPosition = new Vector3(0f, 1.5f, 2f);
        
        [Header("Validación")]
        [Tooltip("Tiempo de espera antes de respawnear nodo (si hay error)")]
        public float errorRespawnDelay = 0.05f;
        
        [Tooltip("Radio de detección global para PlacementZones (metros)")]
        public float globalDetectionRadius = 0.3f;
        
        // ============================================================
        // ESTADO INTERNO DEL EJERCICIO
        // ============================================================
        
        /// <summary>
        /// Cola de nodos pendientes por spawnear.
        /// </summary>
        private Queue<BSTNode> nodesToSpawn;
        
        /// <summary>
        /// Nodo actualmente spawneado (que el usuario debe colocar).
        /// </summary>
        private BSTNode currentSpawnedNode;
        
        /// <summary>
        /// Número total de nodos a colocar.
        /// </summary>
        private int totalNodesToPlace;
        
        /// <summary>
        /// Flag para evitar contar el mismo nodo múltiples veces.
        /// </summary>
        private bool currentNodeWasCounted = false;
        
        // ============================================================
        // IMPLEMENTACIÓN DE MÉTODOS ABSTRACTOS
        // ============================================================
        
        /// <summary>
        /// Setup: Configurar el ejercicio antes de comenzar.
        /// </summary>
        protected override void SetupExercise()
        {
            DebugLog("🔧 Configurando Ejercicio Tipo 1: Inserción Básica...");
            
            // Validar referencias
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
                
                // FASE 2.1: Crear PlacementZones hipotéticas para los hijos del nodo colocado
                treeManager.CreatePlacementZonesForChildren(currentSpawnedNode);
                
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
        
        /// <summary>
        /// FASE 2.1: Generar SOLO la PlacementZone inicial (raíz del árbol).
        /// Las demás zonas se crearán dinámicamente cuando el usuario coloque nodos.
        /// </summary>
        private void GeneratePlacementZones()
        {
            DebugLog("📍 Generando PlacementZone inicial (solo raíz)...");
            
            // Crear SOLO la zona de la raíz
            if (treeManager.rootNode != null)
            {
                GameObject zoneObj = Instantiate(
                    placementZonePrefab,
                    treeManager.rootNode.targetPosition,
                    Quaternion.identity
                );
                
                zoneObj.name = $"PlacementZone_{treeManager.rootNode.nodeValue}";
                
                PlacementZone zone = zoneObj.GetComponent<PlacementZone>();
                
                if (zone != null)
                {
                    // Configurar zona de la raíz
                    zone.Initialize(treeManager.rootNode);
                    zone.detectionRadius = globalDetectionRadius;
                    
                    // Agregar a lista del manager
                    treeManager.allPlacementZones.Add(zone);
                    
                    DebugLog($"✅ PlacementZone inicial creada para raíz (nodo {treeManager.rootNode.nodeValue})");
                }
                else
                {
                    Debug.LogError($"❌ PlacementZone prefab no tiene componente PlacementZone!");
                }
            }
            else
            {
                Debug.LogError("❌ No se puede crear PlacementZone inicial: rootNode es null");
            }
        }
        
        // ============================================================
        // SPAWNEO DE NODOS
        // ============================================================
        
        /// <summary>
        /// Spawnear el siguiente nodo de la cola.
        /// </summary>
        private void SpawnNextNode()
        {
            // Verificar si hay nodos pendientes
            if (nodesToSpawn.Count == 0)
            {
                DebugLog("✅ No hay más nodos por spawnear");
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
        // OVERRIDE DE MÉTODOS VIRTUALES
        // ============================================================
        
        /// <summary>
        /// Override: Obtener progreso actual (0-1).
        /// </summary>
        public override float GetProgressPercentage()
        {
            if (totalNodesToPlace == 0)
                return 0f;
            
            return (float)nodesPlacedCount / totalNodesToPlace;
        }
        
        /// <summary>
        /// Override: Completar ejercicio.
        /// </summary>
        protected override void CompleteExercise()
        {
            base.CompleteExercise();
            
            DebugLog($"🎯 Árbol BST completo:");
            if (nodesToInsert != null && nodesToInsert.Length >= 7)
            {
                DebugLog($"          {nodesToInsert[0]}");
                DebugLog($"         /  \\");
                DebugLog($"       {nodesToInsert[1]}    {nodesToInsert[2]}");
                DebugLog($"      / \\    / \\");
                DebugLog($"    {nodesToInsert[3]}  {nodesToInsert[4]} {nodesToInsert[5]}  {nodesToInsert[6]}");
            }
            
            // Mostrar estadísticas finales
            float accuracy = (totalNodesToPlace / (float)(totalNodesToPlace + errorCount)) * 100f;
            DebugLog($"📊 Precisión: {accuracy:F1}% ({errorCount} errores)");
            DebugLog($"⏱️ Tiempo promedio por nodo: {elapsedTime / totalNodesToPlace:F2}s");
        }
        
        /// <summary>
        /// Override: Reiniciar ejercicio.
        /// </summary>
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
            
            // Llamar a base para resetear estadísticas
            base.RestartExercise();
        }
        
        // ============================================================
        // VALIDACIÓN
        // ============================================================
        
        /// <summary>
        /// Validar que todas las referencias requeridas están asignadas.
        /// </summary>
        private bool ValidateReferences()
        {
            bool valid = true;
            
            if (spawnPoint == null)
            {
                Debug.LogError("❌ Exercise01_Insertion: spawnPoint no está asignado!");
                valid = false;
            }
            
            if (nodePrefab == null)
            {
                Debug.LogError("❌ Exercise01_Insertion: nodePrefab no está asignado!");
                valid = false;
            }
            
            if (placementZonePrefab == null)
            {
                Debug.LogError("❌ Exercise01_Insertion: placementZonePrefab no está asignado!");
                valid = false;
            }
            
            if (treeManager == null)
            {
                Debug.LogError("❌ Exercise01_Insertion: treeManager no está asignado!");
                valid = false;
            }
            
            return valid;
        }
    }
}
