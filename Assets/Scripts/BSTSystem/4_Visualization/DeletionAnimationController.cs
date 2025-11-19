using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// FASE 3 - TAREA 3.3: Sistema de Animación y Reorganización Visual de Eliminación.
// 
// PROPÓSITO:
// Después de ejecutar el algoritmo de eliminación BST (Tarea 3.2), este sistema
// se encarga de reorganizar visualmente el árbol:
// 
// 1. MOVIMIENTO DE NODOS:
//    - Caso 2: Mover hijo a la posición del padre eliminado
//    - Caso 3: Regresar nodo renombrado a su posición original
// 
// 2. CREACIÓN DE CONEXIONES:
//    - Caso 2: Crear Connection_[abuelo]_to_[hijo_reconectado]
//    - Caso 3: Recrear conexiones para el nodo que cambió de valor
// 
// 3. ACTUALIZACIÓN DE REFERENCIAS:
//    - Actualizar targetPosition de nodos afectados
//    - Sincronizar visualTransform.position
// 
// ARQUITECTURA:
// - Clase estática: métodos públicos llamados desde BSTTreeManager
// - Sistema modular: separación entre teletransporte e interpolación
// - Modo opcional: animación suave vs cambio instantáneo

public static class DeletionAnimationController
{
    // ============================================================
    // CONFIGURACIÓN GLOBAL
    // ============================================================
    
    /// <summary>
    /// Velocidad de movimiento de nodos en animación (unidades/segundo)
    /// </summary>
    public static float nodeMovementSpeed = 2f;
    
    /// <summary>
    /// ¿Usar animación suave (lerp) o teletransporte instantáneo?
    /// </summary>
    public static bool useSmoothAnimation = false;
    
    /// <summary>
    /// Duración del fade out para nodos eliminados (segundos)
    /// </summary>
    public static float fadeOutDuration = 0.3f;
    
    /// <summary>
    /// Duración del fade in para nuevas conexiones (segundos)
    /// </summary>
    public static float connectionFadeInDuration = 0.5f;
    
    // ============================================================
    // MÉTODO PRINCIPAL: REORGANIZACIÓN POST-ELIMINACIÓN
    // ============================================================
    
    /// <summary>
    /// FASE 3 - TAREA 3.3: Reorganiza visualmente el árbol después de eliminar un nodo.
    /// Este método coordina todas las acciones necesarias según el caso de eliminación.
    /// 
    /// CASOS:
    /// - Caso 1 (Nodo Hoja): No requiere reorganización visual
    /// - Caso 2 (Un Hijo): Mover hijo a posición del padre + Crear conexión con abuelo
    /// - Caso 3 (Dos Hijos): Regresar nodo renombrado + Recrear sus conexiones
    /// </summary>
    /// <param name="deletedNodeOriginalValue">Valor original del nodo eliminado</param>
    /// <param name="nodeAfterDeletion">Nodo resultante (null si fue Caso 1/2, o nodo renombrado si fue Caso 3)</param>
    /// <param name="deletionCase">Caso de eliminación (1, 2 o 3)</param>
    /// <param name="originalPosition">Posición original del nodo eliminado</param>
    /// <param name="treeManager">Referencia al BSTTreeManager para crear conexiones</param>
    public static void ReorganizeAfterDeletion(
        int deletedNodeOriginalValue,
        BSTNode nodeAfterDeletion,
        int deletionCase,
        Vector3 originalPosition,
        BSTTreeManager treeManager)
    {
        Debug.Log($"[DeletionAnimationController] 🎬 Iniciando reorganización visual - Caso {deletionCase}");
        
        switch (deletionCase)
        {
            case 1:
                // CASO 1: Nodo hoja - No requiere reorganización
                Debug.Log("[DeletionAnimationController] ✅ Caso 1: Sin reorganización necesaria");
                break;
                
            case 2:
                // CASO 2: Nodo con un hijo - Mover hijo a posición del padre
                ReorganizeCase2(deletedNodeOriginalValue, nodeAfterDeletion, originalPosition, treeManager);
                break;
                
            case 3:
                // CASO 3: Nodo con dos hijos - Regresar nodo renombrado
                ReorganizeCase3(deletedNodeOriginalValue, nodeAfterDeletion, originalPosition, treeManager);
                break;
                
            default:
                Debug.LogWarning($"[DeletionAnimationController] ⚠️ Caso de eliminación inválido: {deletionCase}");
                break;
        }
    }
    
    // ============================================================
    // CASO 2: REORGANIZACIÓN CON UN HIJO
    // ============================================================
    
    /// <summary>
    /// Reorganiza el árbol después de eliminar un nodo con un solo hijo.
    /// 
    /// ACCIONES:
    /// 1. Mover hijo a la posición del padre eliminado
    /// 2. Actualizar targetPosition del hijo
    /// 3. Crear nueva conexión con el abuelo (si existe)
    /// </summary>
    private static void ReorganizeCase2(
        int deletedValue,
        BSTNode reconnectedChild,
        Vector3 parentPosition,
        BSTTreeManager treeManager)
    {
        if (reconnectedChild == null)
        {
            Debug.LogWarning("[DeletionAnimationController] ⚠️ Caso 2: Nodo hijo es null");
            return;
        }
        
        Debug.Log($"[DeletionAnimationController] 🔀 Caso 2: Moviendo nodo {reconnectedChild.nodeValue} a posición de nodo {deletedValue}");
        
        // PASO 1: Mover hijo a posición del padre eliminado
        MoveNodeToPosition(reconnectedChild, parentPosition, treeManager);
        
        // PASO 2: Crear conexión con el abuelo (si existe)
        if (reconnectedChild.parentNode != null)
        {
            Debug.Log($"[DeletionAnimationController] 🔗 Creando conexión entre abuelo {reconnectedChild.parentNode.nodeValue} → hijo {reconnectedChild.nodeValue}");
            treeManager.CreateConnectionToParent(reconnectedChild);
        }
        else
        {
            Debug.Log($"[DeletionAnimationController] 👑 Nodo {reconnectedChild.nodeValue} es ahora la raíz (sin abuelo)");
        }
        
        Debug.Log($"[DeletionAnimationController] ✅ Caso 2 completado para nodo {reconnectedChild.nodeValue}");
    }
    
    // ============================================================
    // CASO 3: REORGANIZACIÓN CON DOS HIJOS
    // ============================================================
    
    /// <summary>
    /// Reorganiza el árbol después de eliminar un nodo con dos hijos.
    /// 
    /// ACCIONES:
    /// 1. Regresar nodo renombrado a su posición original
    /// 2. Actualizar targetPosition
    /// 3. Recrear todas las conexiones del nodo renombrado
    /// </summary>
    private static void ReorganizeCase3(
        int deletedValue,
        BSTNode renamedNode,
        Vector3 originalPosition,
        BSTTreeManager treeManager)
    {
        if (renamedNode == null)
        {
            Debug.LogWarning("[DeletionAnimationController] ⚠️ Caso 3: Nodo renombrado es null");
            return;
        }
        
        Debug.Log($"[DeletionAnimationController] 🔄 Caso 3: Regresando nodo {renamedNode.nodeValue} (antes {deletedValue}) a posición original");
        
        // PASO 1: Regresar nodo renombrado a su posición original
        // NOTA (11 Nov 2025 - FIX CASO 3 V4): 
        // El nodo ya fue movido en BSTTreeManager.DeleteNodeVisual()
        // Su visualTransform ya apunta al GameObject correcto en la posición correcta
        Debug.Log($"[DeletionAnimationController] ℹ️ Nodo {renamedNode.nodeValue} ya está en posición correcta: {renamedNode.visualTransform.position}");
        
        // PASO 2: Actualizar targetPosition del nodo lógico
        // Esto asegura que el nodo lógico tenga la posición correcta almacenada
        renamedNode.targetPosition = renamedNode.visualTransform.position;
        Debug.Log($"[DeletionAnimationController] 📍 targetPosition actualizado a: {renamedNode.targetPosition}");
        
        // PASO 3: Recrear conexiones del nodo renombrado
        // IMPORTANTE: Las conexiones se crean DESPUÉS de que el nodo esté en su nueva posición
        // Conexión con el padre (si existe)
        if (renamedNode.parentNode != null)
        {
            Debug.Log($"[DeletionAnimationController] 🔗 Recreando conexión padre {renamedNode.parentNode.nodeValue} → {renamedNode.nodeValue}");
            treeManager.CreateConnectionToParent(renamedNode);
        }
        
        // Conexiones con los hijos (si existen)
        if (renamedNode.leftChild != null)
        {
            Debug.Log($"[DeletionAnimationController] 🔗 Recreando conexión {renamedNode.nodeValue} → hijo izquierdo {renamedNode.leftChild.nodeValue}");
            treeManager.CreateConnectionToParent(renamedNode.leftChild);
        }
        
        if (renamedNode.rightChild != null)
        {
            Debug.Log($"[DeletionAnimationController] 🔗 Recreando conexión {renamedNode.nodeValue} → hijo derecho {renamedNode.rightChild.nodeValue}");
            treeManager.CreateConnectionToParent(renamedNode.rightChild);
        }
        
        // PASO 4 (NUEVO - 11 Nov 2025): Reorganización en cascada del subárbol
        // Si el nodo renombrado tiene hijos, reorganizar todo su subárbol recursivamente
        // Esto garantiza que todos los descendientes se muevan a sus nuevas posiciones correctas
        if (renamedNode.leftChild != null || renamedNode.rightChild != null)
        {
            Debug.Log($"[DeletionAnimationController] 🌳 Nodo {renamedNode.nodeValue} tiene hijos - Iniciando reorganización en cascada");
            ReorganizeSubtree(renamedNode, treeManager);
        }
        else
        {
            Debug.Log($"[DeletionAnimationController] ℹ️ Nodo {renamedNode.nodeValue} no tiene hijos - No se requiere reorganización en cascada");
        }
        
        Debug.Log($"[DeletionAnimationController] ✅ Caso 3 completado para nodo {renamedNode.nodeValue}");
    }
    
    // ============================================================
    // SISTEMA DE REORGANIZACIÓN EN CASCADA (11 Nov 2025 - FIX CASCADING)
    // ============================================================
    
    /// <summary>
    /// FASE 3 MEJORA: Reorganiza recursivamente todo el subárbol de un nodo que fue movido.
    /// Usa BFS (Breadth-First Search) para reorganizar nivel por nivel.
    /// 
    /// Problema resuelto: Cuando un nodo se mueve (ej. sucesor en Caso 3), sus hijos 
    /// se quedaban en posiciones antiguas. Esta función recalcula y actualiza las 
    /// posiciones de todos los descendientes.
    /// 
    /// Ejemplo: Eliminar nodo 30
    /// - Nodo 40 (sucesor) se mueve a posición de nodo 30 ✅
    /// - Nodo 45 (hijo de 40) debe moverse a posición antigua de 40 ✅ (con esta función)
    /// - Si nodo 45 tiene hijos, también se reorganizan recursivamente ✅
    /// </summary>
    /// <param name="movedNode">Nodo que fue movido (ya está en nueva posición)</param>
    /// <param name="treeManager">Referencia al TreeManager para cálculos de posición</param>
    private static void ReorganizeSubtree(BSTNode movedNode, BSTTreeManager treeManager)
    {
        if (movedNode == null)
        {
            Debug.LogWarning("[DeletionAnimationController] ⚠️ ReorganizeSubtree: movedNode es null");
            return;
        }
        
        Debug.Log($"[DeletionAnimationController] 🌳 INICIANDO reorganización en cascada del subárbol de nodo {movedNode.nodeValue}");
        
        // BFS Queue para reorganización nivel por nivel
        Queue<BSTNode> queue = new Queue<BSTNode>();
        
        // Agregar hijos del nodo movido (el nodo movido ya está en posición correcta)
        if (movedNode.leftChild != null)
        {
            queue.Enqueue(movedNode.leftChild);
            Debug.Log($"[DeletionAnimationController] 📋 Agregado a cola: hijo izquierdo {movedNode.leftChild.nodeValue}");
        }
        
        if (movedNode.rightChild != null)
        {
            queue.Enqueue(movedNode.rightChild);
            Debug.Log($"[DeletionAnimationController] 📋 Agregado a cola: hijo derecho {movedNode.rightChild.nodeValue}");
        }
        
        int nodesReorganized = 0;
        
        // Procesar cada nodo en la cola
        while (queue.Count > 0)
        {
            BSTNode currentNode = queue.Dequeue();
            
            if (currentNode == null || currentNode.parentNode == null)
            {
                Debug.LogWarning($"[DeletionAnimationController] ⚠️ Nodo o padre es null, saltando...");
                continue;
            }
            
            // Calcular nueva posición basada en la posición ACTUAL del padre
            // Importante: El padre ya fue reorganizado en iteraciones anteriores (BFS garantiza orden)
            Vector3 parentCurrentPosition = currentNode.parentNode.targetPosition;
            bool isLeft = (currentNode.parentNode.leftChild == currentNode);
            
            Vector3 newPosition = treeManager.CalculateChildPosition(
                parentCurrentPosition,
                currentNode.treeDepth,
                isLeft
            );
            
            // Actualizar posición visual (GameObject) PRIMERO
            if (currentNode.visualTransform != null)
            {
                currentNode.visualTransform.position = newPosition;
                
                // CRÍTICO (11 Nov 2025 - FIX TREE HEIGHT BUG):
                // Sincronizar targetPosition con la posición visual DESPUÉS de mover
                // Esto garantiza que UpdateTreeHeight() use la posición correcta
                currentNode.targetPosition = newPosition;
                
                nodesReorganized++;
                
                Debug.Log($"[DeletionAnimationController] 📍 Nodo {currentNode.nodeValue} reposicionado: " +
                          $"Padre {currentNode.parentNode.nodeValue} en {parentCurrentPosition} → " +
                          $"Hijo {'('}{'i'}zq:{isLeft}{')'} en {newPosition}");
            }
            else
            {
                Debug.LogWarning($"[DeletionAnimationController] ⚠️ Nodo {currentNode.nodeValue} no tiene visualTransform");
            }
            
            // Agregar hijos a la cola para procesamiento recursivo
            if (currentNode.leftChild != null)
            {
                queue.Enqueue(currentNode.leftChild);
                Debug.Log($"[DeletionAnimationController] 📋 Agregado a cola: hijo izquierdo {currentNode.leftChild.nodeValue}");
            }
            
            if (currentNode.rightChild != null)
            {
                queue.Enqueue(currentNode.rightChild);
                Debug.Log($"[DeletionAnimationController] 📋 Agregado a cola: hijo derecho {currentNode.rightChild.nodeValue}");
            }
        }
        
        Debug.Log($"[DeletionAnimationController] ✅ Reorganización en cascada COMPLETADA: {nodesReorganized} nodos reposicionados");
    }
    
    // ============================================================
    // SISTEMA DE MOVIMIENTO DE NODOS
    // ============================================================
    
    /// <summary>
    /// Mueve un nodo a una nueva posición (teletransporte o animación).
    /// También actualiza targetPosition para mantener consistencia.
    /// </summary>
    /// <param name="node">Nodo a mover</param>
    /// <param name="newPosition">Nueva posición destino</param>
    /// <param name="treeManager">Referencia al TreeManager (para coroutines)</param>
    private static void MoveNodeToPosition(BSTNode node, Vector3 newPosition, BSTTreeManager treeManager)
    {
        if (node == null || node.visualTransform == null)
        {
            Debug.LogWarning("[DeletionAnimationController] ⚠️ MoveNodeToPosition: Nodo o visualTransform es null");
            return;
        }
        
        // Actualizar targetPosition lógico
        node.targetPosition = newPosition;
        
        if (useSmoothAnimation)
        {
            // Animación suave con coroutine
            treeManager.StartCoroutine(MoveNodeSmoothly(node, newPosition));
        }
        else
        {
            // Teletransporte instantáneo
            node.visualTransform.position = newPosition;
            Debug.Log($"[DeletionAnimationController] 📍 Nodo {node.nodeValue} teletransportado a {newPosition}");
        }
    }
    
    /// <summary>
    /// Coroutine para mover un nodo suavemente con interpolación.
    /// </summary>
    private static IEnumerator MoveNodeSmoothly(BSTNode node, Vector3 targetPosition)
    {
        if (node == null || node.visualTransform == null)
        {
            Debug.LogWarning("[DeletionAnimationController] ⚠️ MoveNodeSmoothly: Nodo o visualTransform es null");
            yield break;
        }
        
        Vector3 startPosition = node.visualTransform.position;
        float distance = Vector3.Distance(startPosition, targetPosition);
        float duration = distance / nodeMovementSpeed;
        float elapsed = 0f;
        
        Debug.Log($"[DeletionAnimationController] 🎬 Animando movimiento de nodo {node.nodeValue} ({duration:F2}s)");
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // Interpolación suave (ease out)
            t = 1f - Mathf.Pow(1f - t, 3f);
            
            if (node.visualTransform != null)
            {
                node.visualTransform.position = Vector3.Lerp(startPosition, targetPosition, t);
            }
            else
            {
                Debug.LogWarning("[DeletionAnimationController] ⚠️ visualTransform destruido durante animación");
                yield break;
            }
            
            yield return null;
        }
        
        // Asegurar posición final exacta
        if (node.visualTransform != null)
        {
            node.visualTransform.position = targetPosition;
            Debug.Log($"[DeletionAnimationController] ✅ Nodo {node.nodeValue} llegó a posición final");
        }
    }
    
    // ============================================================
    // SISTEMA DE ANIMACIÓN DE FADE
    // ============================================================
    
    /// <summary>
    /// Aplica efecto de fade out a un GameObject antes de destruirlo.
    /// NOTA: Requiere Renderer con material que soporte alpha blending.
    /// </summary>
    /// <param name="targetObject">GameObject a desvanecer</param>
    /// <param name="destroyAfterFade">¿Destruir el objeto después del fade?</param>
    /// <param name="monoBehaviourHost">MonoBehaviour para ejecutar coroutine</param>
    public static void FadeOutAndDestroy(GameObject targetObject, bool destroyAfterFade, MonoBehaviour monoBehaviourHost)
    {
        if (targetObject == null || monoBehaviourHost == null)
        {
            Debug.LogWarning("[DeletionAnimationController] ⚠️ FadeOutAndDestroy: Objeto o host es null");
            return;
        }
        
        monoBehaviourHost.StartCoroutine(FadeOutCoroutine(targetObject, destroyAfterFade));
    }
    
    /// <summary>
    /// Coroutine para fade out progresivo.
    /// </summary>
    private static IEnumerator FadeOutCoroutine(GameObject targetObject, bool destroyAfter)
    {
        Renderer renderer = targetObject.GetComponentInChildren<Renderer>();
        
        if (renderer == null)
        {
            Debug.LogWarning("[DeletionAnimationController] ⚠️ FadeOutCoroutine: Objeto sin Renderer");
            if (destroyAfter) Object.Destroy(targetObject);
            yield break;
        }
        
        Material material = renderer.material;
        Color originalColor = material.color;
        float elapsed = 0f;
        
        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOutDuration);
            
            Color newColor = originalColor;
            newColor.a = alpha;
            material.color = newColor;
            
            yield return null;
        }
        
        if (destroyAfter)
        {
            Object.Destroy(targetObject);
            Debug.Log("[DeletionAnimationController] 💥 GameObject destruido después de fade out");
        }
    }
    
    // ============================================================
    // UTILIDADES DE DEPURACIÓN
    // ============================================================
    
    /// <summary>
    /// Muestra información detallada del estado de reorganización.
    /// </summary>
    public static void LogReorganizationState(BSTNode node, string context)
    {
        if (node == null)
        {
            Debug.Log($"[DeletionAnimationController] 🔍 {context}: Nodo es null");
            return;
        }
        
        Debug.Log($"[DeletionAnimationController] 🔍 {context}:");
        Debug.Log($"  - Valor: {node.nodeValue}");
        Debug.Log($"  - Posición visual: {(node.visualTransform != null ? node.visualTransform.position.ToString() : "null")}");
        Debug.Log($"  - Target position: {node.targetPosition}");
        Debug.Log($"  - Padre: {(node.parentNode != null ? node.parentNode.nodeValue.ToString() : "null")}");
        Debug.Log($"  - Hijo izq: {(node.leftChild != null ? node.leftChild.nodeValue.ToString() : "null")}");
        Debug.Log($"  - Hijo der: {(node.rightChild != null ? node.rightChild.nodeValue.ToString() : "null")}");
    }
}
