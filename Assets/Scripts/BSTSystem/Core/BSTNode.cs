using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Estructura de datos para un nodo del árbol BST
// Representa la lógica del nodo (sin componentes visuales)
// Regla BST: valores menores a la izquierda, mayores a la derecha
public class BSTNode : MonoBehaviour
{
    // Datos del nodo
    [Header("Datos del Nodo")]
    [Tooltip("Valor numérico que representa este nodo en el árbol BST")]
    public int nodeValue;

    [Tooltip("Marca si este nodo es la raíz del árbol (no tiene padre)")]
    public bool isRoot = false;

    // Referencias en el árbol
    [Header("Referencias del Árbol")]
    [Tooltip("Nodo padre en la jerarquía del árbol (null si es raíz)")]
    public BSTNode parentNode;

    [Tooltip("Hijo izquierdo: almacena valores MENORES que este nodo")]
    public BSTNode leftChild;

    [Tooltip("Hijo derecho: almacena valores MAYORES que este nodo")]
    public BSTNode rightChild;

    // Información de posición
    [Header("Información de Posición")]
    [Tooltip("Profundidad en el árbol: 0=raíz, 1=nivel 1, 2=nivel 2...")]
    public int treeDepth = 0;

    [Tooltip("Indica si este nodo es el hijo IZQUIERDO de su padre")]
    public bool isLeftChild = false;

    [Tooltip("Indica si este nodo es el hijo DERECHO de su padre")]
    public bool isRightChild = false;

    // Estado de interacción
    [Header("Estado de Interacción")]
    [Tooltip("¿El jugador ya colocó correctamente este nodo en su posición?")]
    public bool isPlaced = false;

    [Tooltip("Posición en el mundo donde debe colocarse este nodo")]
    public Vector3 targetPosition;

    // Referencia al GameObject visual del nodo (para los LineRenderer)
    [HideInInspector]
    public Transform visualTransform;

    // Inicializa el nodo con su valor y profundidad
    // Llamado por BSTTreeManager al construir el árbol
    public void InitializeNode(int value, int depth, BSTNode parent = null)
    {
        nodeValue = value;
        treeDepth = depth;
        parentNode = parent;
        isRoot = (parent == null);
        
        Debug.Log($"[BSTNode] Nodo inicializado - Valor: {nodeValue}, Profundidad: {treeDepth}, Es raíz: {isRoot}");
    }

    // Configura este nodo como hijo izquierdo
    // Regla BST: el hijo izquierdo tiene valor MENOR que el padre
    public void SetAsLeftChild()
    {
        isLeftChild = true;
        isRightChild = false;
        Debug.Log($"[BSTNode] Nodo {nodeValue} configurado como HIJO IZQUIERDO de {parentNode?.nodeValue}");
    }

    // Configura este nodo como hijo derecho
    // Regla BST: el hijo derecho tiene valor MAYOR que el padre
    public void SetAsRightChild()
    {
        isRightChild = true;
        isLeftChild = false;
        Debug.Log($"[BSTNode] Nodo {nodeValue} configurado como HIJO DERECHO de {parentNode?.nodeValue}");
    }

    // Marca el nodo como colocado correctamente
    public void MarkAsPlaced()
    {
        isPlaced = true;
        Debug.Log($"[BSTNode] ✅ Nodo {nodeValue} COLOCADO CORRECTAMENTE en posición {targetPosition}");
    }

    // Verifica si es una hoja (nodo sin hijos)
    public bool IsLeaf()
    {
        return (leftChild == null && rightChild == null);
    }

    // Cuenta cuántos hijos tiene (0, 1 o 2)
    public int GetChildCount()
    {
        int count = 0;
        if (leftChild != null) count++;
        if (rightChild != null) count++;
        return count;
    }

    // Representación en texto para debug
    public override string ToString()
    {
        string parentValue = parentNode != null ? parentNode.nodeValue.ToString() : "ninguno";
        string leftValue = leftChild != null ? leftChild.nodeValue.ToString() : "ninguno";
        string rightValue = rightChild != null ? rightChild.nodeValue.ToString() : "ninguno";
        
        return $"Nodo[{nodeValue}] - Padre:{parentValue}, Izq:{leftValue}, Der:{rightValue}, Profundidad:{treeDepth}, Colocado:{isPlaced}";
    }

    void Start()
    {
        // La inicialización se hace con InitializeNode() desde BSTTreeManager
    }

    // Actualiza el nombre del GameObject para identificarlo fácilmente
    void OnValidate()
    {
        if (Application.isPlaying && nodeValue != 0)
        {
            gameObject.name = $"BSTNode_{nodeValue}";
        }
    }
}
