using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// FASE 3 - TAREA 3.1: Algoritmo de eliminacion de nodos en BST.
// Este script contiene la logica pura para eliminar nodos del arbol binario de busqueda.
// Maneja los 3 casos clasicos: nodo hoja, nodo con un hijo, nodo con dos hijos.

// FASE 3 - TAREA 3.3: Estructura de resultado de eliminacion
// Almacena informacion sobre el resultado de la eliminacion para reorganizacion visual
public struct DeletionResult
{
    public BSTNode newRoot;              // Nueva raiz del arbol
    public int deletionCase;             // Caso de eliminacion (1, 2 o 3)
    public BSTNode affectedNode;         // Nodo afectado (hijo reconectado en Caso 2, nodo renombrado en Caso 3)
    public int originalValue;            // Valor original del nodo eliminado
    public Vector3 originalPosition;     // Posicion original del nodo eliminado
}

public static class BSTDeletionAlgorithm
{
    // ============================================================
    // METODO PRINCIPAL DE ELIMINACION (VERSION ORIGINAL)
    // ============================================================
    
    // Elimina un nodo del arbol BST y reorganiza la estructura.
    // Parametros:
    //   - nodeToDelete: el nodo que se va a eliminar del arbol.
    //   - rootNode: referencia a la raiz del arbol (puede cambiar si eliminamos la raiz).
    // Retorna: la nueva raiz del arbol (puede ser diferente si eliminamos la raiz original).
    public static BSTNode DeleteNode(BSTNode nodeToDelete, BSTNode rootNode)
    {
        if (nodeToDelete == null)
        {
            Debug.LogWarning("⚠️ BSTDeletionAlgorithm: Intento de eliminar nodo null.");
            return rootNode;
        }

        Debug.Log($"🗑️ Iniciando eliminacion del nodo con valor {nodeToDelete.nodeValue}");

        // Determinar cual caso de eliminacion aplicar.
        if (nodeToDelete.leftChild == null && nodeToDelete.rightChild == null)
        {
            // CASO 1: Nodo hoja (sin hijos).
            return DeleteLeafNode(nodeToDelete, rootNode);
        }
        else if (nodeToDelete.leftChild == null || nodeToDelete.rightChild == null)
        {
            // CASO 2: Nodo con UN solo hijo.
            return DeleteNodeWithOneChild(nodeToDelete, rootNode);
        }
        else
        {
            // CASO 3: Nodo con DOS hijos.
            return DeleteNodeWithTwoChildren(nodeToDelete, rootNode);
        }
    }

    // ============================================================
    // METODO PRINCIPAL DE ELIMINACION (VERSION EXTENDIDA PARA TAREA 3.3)
    // ============================================================
    
    /// <summary>
    /// FASE 3 - TAREA 3.3: Elimina un nodo y retorna informacion detallada para reorganizacion visual.
    /// </summary>
    public static DeletionResult DeleteNodeWithDetails(BSTNode nodeToDelete, BSTNode rootNode)
    {
        DeletionResult result = new DeletionResult
        {
            newRoot = rootNode,
            deletionCase = 0,
            affectedNode = null,
            originalValue = nodeToDelete != null ? nodeToDelete.nodeValue : 0,
            originalPosition = nodeToDelete != null ? nodeToDelete.targetPosition : Vector3.zero
        };

        if (nodeToDelete == null)
        {
            Debug.LogWarning("⚠️ BSTDeletionAlgorithm: Intento de eliminar nodo null.");
            return result;
        }

        Debug.Log($"🗑️ Iniciando eliminacion con detalles del nodo {nodeToDelete.nodeValue}");

        // Determinar caso de eliminacion
        if (nodeToDelete.leftChild == null && nodeToDelete.rightChild == null)
        {
            // CASO 1: Nodo hoja
            result.deletionCase = 1;
            result.affectedNode = null;
            result.newRoot = DeleteLeafNode(nodeToDelete, rootNode);
        }
        else if (nodeToDelete.leftChild == null || nodeToDelete.rightChild == null)
        {
            // CASO 2: Nodo con un hijo
            result.deletionCase = 2;
            result.affectedNode = nodeToDelete.leftChild != null ? nodeToDelete.leftChild : nodeToDelete.rightChild;
            result.newRoot = DeleteNodeWithOneChild(nodeToDelete, rootNode);
        }
        else
        {
            // CASO 3: Nodo con dos hijos
            result.deletionCase = 3;
            result.affectedNode = nodeToDelete; // El nodo que cambio de valor
            result.newRoot = DeleteNodeWithTwoChildren(nodeToDelete, rootNode);
        }

        Debug.Log($"✅ Eliminacion completada - Caso {result.deletionCase}");
        return result;
    }

    // ============================================================
    // CASO 1: ELIMINACION DE NODO HOJA
    // ============================================================
    
    // Elimina un nodo que no tiene hijos (nodo hoja).
    // Este es el caso mas simple: solo desconectamos del padre.
    private static BSTNode DeleteLeafNode(BSTNode leafNode, BSTNode rootNode)
    {
        Debug.Log($"🍃 Caso 1: Eliminando nodo hoja (valor {leafNode.nodeValue})");

        // Si es la raiz, el arbol queda vacio.
        if (leafNode.isRoot)
        {
            Debug.Log("🌳 El arbol quedo vacio (eliminamos la raiz que era hoja).");
            return null;
        }

        // Desconectar del padre.
        BSTNode parent = leafNode.parentNode;
        if (parent != null)
        {
            if (leafNode.isLeftChild)
            {
                parent.leftChild = null;
                Debug.Log($"✂️ Desconectado hijo izquierdo del nodo {parent.nodeValue}");
            }
            else if (leafNode.isRightChild)
            {
                parent.rightChild = null;
                Debug.Log($"✂️ Desconectado hijo derecho del nodo {parent.nodeValue}");
            }
        }

        return rootNode;
    }

    // ============================================================
    // CASO 2: ELIMINACION DE NODO CON UN HIJO
    // ============================================================
    
    // Elimina un nodo que tiene exactamente un hijo.
    // Solucion: conectar el hijo directamente con el abuelo (bypassear el nodo eliminado).
    private static BSTNode DeleteNodeWithOneChild(BSTNode nodeToDelete, BSTNode rootNode)
    {
        Debug.Log($"🔗 Caso 2: Eliminando nodo con un hijo (valor {nodeToDelete.nodeValue})");

        // Identificar cual es el hijo que existe.
        BSTNode childNode = nodeToDelete.leftChild != null ? nodeToDelete.leftChild : nodeToDelete.rightChild;

        // Si eliminamos la raiz, el hijo se convierte en la nueva raiz.
        if (nodeToDelete.isRoot)
        {
            Debug.Log($"👑 El nodo {childNode.nodeValue} se convierte en la nueva raiz.");
            childNode.isRoot = true;
            childNode.parentNode = null;
            childNode.isLeftChild = false;
            childNode.isRightChild = false;
            return childNode;
        }

        // Conectar el hijo con el abuelo.
        BSTNode parent = nodeToDelete.parentNode;
        if (parent != null)
        {
            if (nodeToDelete.isLeftChild)
            {
                parent.leftChild = childNode;
                childNode.isLeftChild = true;
                childNode.isRightChild = false;
                Debug.Log($"🔄 Hijo {childNode.nodeValue} ahora es hijo izquierdo de {parent.nodeValue}");
            }
            else if (nodeToDelete.isRightChild)
            {
                parent.rightChild = childNode;
                childNode.isLeftChild = false;
                childNode.isRightChild = true;
                Debug.Log($"🔄 Hijo {childNode.nodeValue} ahora es hijo derecho de {parent.nodeValue}");
            }

            childNode.parentNode = parent;
        }

        return rootNode;
    }

    // ============================================================
    // CASO 3: ELIMINACION DE NODO CON DOS HIJOS
    // ============================================================
    
    // Elimina un nodo que tiene dos hijos.
    // Solucion: encontrar el sucesor inorden (minimo del subarbol derecho),
    // copiar su valor al nodo actual, y eliminar el sucesor recursivamente.
    private static BSTNode DeleteNodeWithTwoChildren(BSTNode nodeToDelete, BSTNode rootNode)
    {
        Debug.Log($"🌿 Caso 3: Eliminando nodo con dos hijos (valor {nodeToDelete.nodeValue})");

        // Encontrar el sucesor inorden.
        BSTNode successor = FindInorderSuccessor(nodeToDelete);

        if (successor == null)
        {
            Debug.LogError("❌ Error: No se encontro sucesor inorden.");
            return rootNode;
        }

        Debug.Log($"🔍 Sucesor inorden encontrado: {successor.nodeValue}");

        // Copiar el valor del sucesor al nodo actual.
        int successorValue = successor.nodeValue;
        nodeToDelete.nodeValue = successorValue;
        Debug.Log($"📝 Valor {successorValue} copiado al nodo eliminado.");

        // Eliminar el sucesor recursivamente (el sucesor tiene maximo 1 hijo).
        if (successor.leftChild == null && successor.rightChild == null)
        {
            DeleteLeafNode(successor, rootNode);
        }
        else
        {
            DeleteNodeWithOneChild(successor, rootNode);
        }

        return rootNode;
    }

    // ============================================================
    // METODO AUXILIAR: ENCONTRAR SUCESOR INORDEN
    // ============================================================
    
    // Encuentra el sucesor inorden de un nodo.
    // El sucesor inorden es el nodo mas pequeno del subarbol derecho.
    // (El nodo mas a la izquierda del hijo derecho).
    public static BSTNode FindInorderSuccessor(BSTNode node)
    {
        if (node == null || node.rightChild == null)
        {
            Debug.LogWarning("⚠️ No se puede encontrar sucesor: nodo null o sin hijo derecho.");
            return null;
        }

        // Ir al hijo derecho.
        BSTNode current = node.rightChild;

        // Moverse hacia la izquierda hasta encontrar el minimo.
        while (current.leftChild != null)
        {
            current = current.leftChild;
        }

        Debug.Log($"✅ Sucesor inorden: {current.nodeValue}");
        return current;
    }

    // ============================================================
    // METODO AUXILIAR: ENCONTRAR PREDECESOR INORDEN
    // ============================================================
    
    // Encuentra el predecesor inorden de un nodo.
    // El predecesor inorden es el nodo mas grande del subarbol izquierdo.
    // (El nodo mas a la derecha del hijo izquierdo).
    // Nota: Este metodo es opcional, solo se usa si queremos usar predecesor en vez de sucesor.
    public static BSTNode FindInorderPredecessor(BSTNode node)
    {
        if (node == null || node.leftChild == null)
        {
            Debug.LogWarning("⚠️ No se puede encontrar predecesor: nodo null o sin hijo izquierdo.");
            return null;
        }

        // Ir al hijo izquierdo.
        BSTNode current = node.leftChild;

        // Moverse hacia la derecha hasta encontrar el maximo.
        while (current.rightChild != null)
        {
            current = current.rightChild;
        }

        Debug.Log($"✅ Predecesor inorden: {current.nodeValue}");
        return current;
    }

    // ============================================================
    // METODO AUXILIAR: BUSCAR NODO POR VALOR
    // ============================================================
    
    // Busca un nodo en el arbol por su valor numerico.
    // Util para encontrar el nodo a eliminar cuando solo conocemos su valor.
    public static BSTNode FindNodeByValue(BSTNode root, int value)
    {
        if (root == null)
        {
            return null;
        }

        if (root.nodeValue == value)
        {
            return root;
        }

        // Buscar en subarbol izquierdo o derecho segun reglas BST.
        if (value < root.nodeValue)
        {
            return FindNodeByValue(root.leftChild, value);
        }
        else
        {
            return FindNodeByValue(root.rightChild, value);
        }
    }

    // ============================================================
    // METODO DE VALIDACION
    // ============================================================
    
    // Valida que el arbol siga siendo un BST valido despues de la eliminacion.
    // Retorna true si el arbol es valido, false si hay violaciones.
    public static bool ValidateBSTStructure(BSTNode root)
    {
        return ValidateBSTRecursive(root, int.MinValue, int.MaxValue);
    }

    // Validacion recursiva del BST.
    // Verifica que todos los nodos cumplan la propiedad BST.
    private static bool ValidateBSTRecursive(BSTNode node, int minValue, int maxValue)
    {
        if (node == null)
        {
            return true;
        }

        // Verificar que el valor este en el rango permitido.
        if (node.nodeValue <= minValue || node.nodeValue >= maxValue)
        {
            Debug.LogError($"❌ Violacion BST: Nodo {node.nodeValue} fuera de rango [{minValue}, {maxValue}]");
            return false;
        }

        // Validar subarbol izquierdo y derecho recursivamente.
        bool leftValid = ValidateBSTRecursive(node.leftChild, minValue, node.nodeValue);
        bool rightValid = ValidateBSTRecursive(node.rightChild, node.nodeValue, maxValue);

        return leftValid && rightValid;
    }
}
