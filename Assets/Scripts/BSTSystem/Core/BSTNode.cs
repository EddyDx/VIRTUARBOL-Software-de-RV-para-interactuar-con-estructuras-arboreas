using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Esta clase representa la lógica de un nodo del árbol BST
// Cada nodo guarda su valor, referencias a sus hijos y su posición en el árbol
public class BSTNode : MonoBehaviour
{
    [Header("Datos del Nodo")]
    [Tooltip("Valor numérico que representa este nodo en el árbol BST")]
    public int nodeValue;

    [Tooltip("Marca si este nodo es la raíz del árbol")]
    public bool isRoot = false;

    [Header("Referencias del Árbol")]
    [Tooltip("Nodo padre en la jerarquía del árbol")]
    public BSTNode parentNode;

    [Tooltip("Hijo izquierdo: almacena valores menores")]
    public BSTNode leftChild;

    [Tooltip("Hijo derecho: almacena valores mayores")]
    public BSTNode rightChild;

    [Header("Información de Posición")]
    [Tooltip("Profundidad en el árbol: 0=raíz, 1=nivel 1, etc")]
    public int treeDepth = 0;

    [Tooltip("Indica si este nodo es el hijo izquierdo de su padre")]
    public bool isLeftChild = false;

    [Tooltip("Indica si este nodo es el hijo derecho de su padre")]
    public bool isRightChild = false;

    [Header("Estado de Interacción")]
    [Tooltip("Indica si el jugador ya colocó este nodo correctamente")]
    public bool isPlaced = false;

    [Tooltip("Posición donde debe colocarse este nodo")]
    public Vector3 targetPosition;

    // Esta referencia apunta al objeto visual que se mueve en el espacio 3D
    [HideInInspector]
    public Transform visualTransform;

    // Esta función inicializa el nodo con su valor y profundidad en el árbol
    public void InitializeNode(int value, int depth, BSTNode parent = null)
    {
        nodeValue = value;
        treeDepth = depth;
        parentNode = parent;
        isRoot = (parent == null);
        
        Debug.Log($"[BSTNode] Nodo inicializado - Valor: {nodeValue}, Profundidad: {treeDepth}, Es raíz: {isRoot}");
    }

    // Esta función marca el nodo como hijo izquierdo de su padre
    public void SetAsLeftChild()
    {
        isLeftChild = true;
        isRightChild = false;
        Debug.Log($"[BSTNode] Nodo {nodeValue} configurado como HIJO IZQUIERDO de {parentNode?.nodeValue}");
    }

    // Esta función marca el nodo como hijo derecho de su padre

    // Esta función marca el nodo como hijo derecho de su padre
    public void SetAsRightChild()
    {
        isRightChild = true;
        isLeftChild = false;
        Debug.Log($"[BSTNode] Nodo {nodeValue} configurado como HIJO DERECHO de {parentNode?.nodeValue}");
    }

    // Esta función marca que el nodo fue colocado correctamente por el jugador
    public void MarkAsPlaced()
    {
        isPlaced = true;
        Debug.Log($"[BSTNode] ✅ Nodo {nodeValue} COLOCADO CORRECTAMENTE en posición {targetPosition}");
    }

    // Esta función verifica si el nodo es una hoja, es decir que no tiene hijos
    public bool IsLeaf()
    {
        return (leftChild == null && rightChild == null);
    }

    // Esta función devuelve la cantidad de hijos que tiene el nodo
    public int GetChildCount()
    {
        int count = 0;
        if (leftChild != null) count++;
        if (rightChild != null) count++;
        return count;
    }

    // Esta función genera un texto con la información del nodo para debug
    public override string ToString()
    {
        string parentValue = parentNode != null ? parentNode.nodeValue.ToString() : "ninguno";
        string leftValue = leftChild != null ? leftChild.nodeValue.ToString() : "ninguno";
        string rightValue = rightChild != null ? rightChild.nodeValue.ToString() : "ninguno";
        
        return $"Nodo[{nodeValue}] - Padre:{parentValue}, Izq:{leftValue}, Der:{rightValue}, Profundidad:{treeDepth}, Colocado:{isPlaced}";
    }

    void Start()
    {
    }

    void OnValidate()
    {
        if (Application.isPlaying && nodeValue != 0)
        {
            gameObject.name = $"BSTNode_{nodeValue}";
        }
    }
}
