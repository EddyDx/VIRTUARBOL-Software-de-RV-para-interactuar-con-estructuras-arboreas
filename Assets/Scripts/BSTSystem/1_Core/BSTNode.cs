using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// FASE 1: Estructura de datos para un nodo del árbol binario de búsqueda (BST).
/// Esta clase representa la LÓGICA PURA del nodo, sin componentes visuales.
/// 
/// CONCEPTOS IMPORTANTES PARA PRINCIPIANTES:
/// - Un BST es un árbol donde cada nodo tiene máximo 2 hijos (izquierdo y derecho)
/// - Regla: valores menores van a la IZQUIERDA, valores mayores a la DERECHA
/// - Cada nodo almacena: su valor, referencia al padre, y referencias a sus hijos
/// </summary>
public class BSTNode : MonoBehaviour
{
    // ============================================================
    // VARIABLES PÚBLICAS (visibles en el Inspector de Unity)
    // ============================================================
    
    /// <summary>
    /// El valor numérico que almacena este nodo del árbol.
    /// Ejemplo: 50, 30, 70, etc.
    /// </summary>
    [Header("Datos del Nodo")]
    [Tooltip("Valor numérico que representa este nodo en el árbol BST")]
    public int nodeValue;

    /// <summary>
    /// ¿Es este nodo la raíz del árbol? (el primer nodo, sin padre)
    /// </summary>
    [Tooltip("Marca si este nodo es la raíz del árbol (no tiene padre)")]
    public bool isRoot = false;

    // ============================================================
    // REFERENCIAS A OTROS NODOS (estructura del árbol)
    // ============================================================
    
    /// <summary>
    /// Referencia al nodo padre (el nodo "superior" en el árbol).
    /// Si es null, este nodo es la raíz.
    /// </summary>
    [Header("Referencias del Árbol")]
    [Tooltip("Nodo padre en la jerarquía del árbol (null si es raíz)")]
    public BSTNode parentNode;

    /// <summary>
    /// Referencia al hijo izquierdo (valores MENORES que este nodo).
    /// </summary>
    [Tooltip("Hijo izquierdo: almacena valores MENORES que este nodo")]
    public BSTNode leftChild;

    /// <summary>
    /// Referencia al hijo derecho (valores MAYORES que este nodo).
    /// </summary>
    [Tooltip("Hijo derecho: almacena valores MAYORES que este nodo")]
    public BSTNode rightChild;

    // ============================================================
    // INFORMACIÓN DE POSICIÓN EN EL ÁRBOL
    // ============================================================
    
    /// <summary>
    /// Nivel de profundidad en el árbol (0 = raíz, 1 = hijos de raíz, etc.)
    /// </summary>
    [Header("Información de Posición")]
    [Tooltip("Profundidad en el árbol: 0=raíz, 1=nivel 1, 2=nivel 2...")]
    public int treeDepth = 0;

    /// <summary>
    /// ¿Es este nodo un hijo izquierdo de su padre?
    /// </summary>
    [Tooltip("Indica si este nodo es el hijo IZQUIERDO de su padre")]
    public bool isLeftChild = false;

    /// <summary>
    /// ¿Es este nodo un hijo derecho de su padre?
    /// </summary>
    [Tooltip("Indica si este nodo es el hijo DERECHO de su padre")]
    public bool isRightChild = false;

    // ============================================================
    // ESTADO DEL NODO EN EL JUEGO
    // ============================================================
    
    /// <summary>
    /// ¿Este nodo ya ha sido colocado correctamente por el jugador?
    /// </summary>
    [Header("Estado de Interacción")]
    [Tooltip("¿El jugador ya colocó correctamente este nodo en su posición?")]
    public bool isPlaced = false;

    /// <summary>
    /// Posición objetivo donde debe ser colocado este nodo en el espacio 3D.
    /// Esta posición se calcula automáticamente según las reglas del BST.
    /// </summary>
    [Tooltip("Posición en el mundo donde debe colocarse este nodo")]
    public Vector3 targetPosition;

    /// <summary>
    /// FASE 7: Referencia al GameObject visual que se mueve en el espacio 3D.
    /// Los LineRenderer necesitan esta referencia para obtener la posición REAL del nodo.
    /// </summary>
    [HideInInspector]
    public Transform visualTransform;

    // ============================================================
    // MÉTODOS PÚBLICOS
    // ============================================================

    /// <summary>
    /// Inicializa el nodo con su valor y profundidad.
    /// NOTA PARA PRINCIPIANTES: Este método será llamado por BSTTreeManager
    /// cuando construya el árbol al inicio del juego.
    /// </summary>
    /// <param name="value">Valor numérico del nodo (ej: 50, 30, 70)</param>
    /// <param name="depth">Profundidad en el árbol (0=raíz, 1=nivel 1...)</param>
    /// <param name="parent">Referencia al nodo padre (null si es raíz)</param>
    public void InitializeNode(int value, int depth, BSTNode parent = null)
    {
        // Asignamos el valor numérico
        nodeValue = value;
        
        // Asignamos la profundidad
        treeDepth = depth;
        
        // Asignamos el padre
        parentNode = parent;
        
        // Si no tiene padre, es la raíz
        isRoot = (parent == null);
        
        // Log de depuración (ayuda a ver en consola que el nodo se creó correctamente)
        Debug.Log($"[BSTNode] Nodo inicializado - Valor: {nodeValue}, Profundidad: {treeDepth}, Es raíz: {isRoot}");
    }

    /// <summary>
    /// Establece este nodo como hijo izquierdo de su padre.
    /// REGLA BST: El hijo izquierdo siempre tiene un valor MENOR que el padre.
    /// </summary>
    public void SetAsLeftChild()
    {
        isLeftChild = true;
        isRightChild = false;
        Debug.Log($"[BSTNode] Nodo {nodeValue} configurado como HIJO IZQUIERDO de {parentNode?.nodeValue}");
    }

    /// <summary>
    /// Establece este nodo como hijo derecho de su padre.
    /// REGLA BST: El hijo derecho siempre tiene un valor MAYOR que el padre.
    /// </summary>
    public void SetAsRightChild()
    {
        isRightChild = true;
        isLeftChild = false;
        Debug.Log($"[BSTNode] Nodo {nodeValue} configurado como HIJO DERECHO de {parentNode?.nodeValue}");
    }

    /// <summary>
    /// Marca este nodo como correctamente colocado por el jugador.
    /// </summary>
    public void MarkAsPlaced()
    {
        isPlaced = true;
        Debug.Log($"[BSTNode] ✅ Nodo {nodeValue} COLOCADO CORRECTAMENTE en posición {targetPosition}");
    }

    /// <summary>
    /// Verifica si este nodo es una hoja (no tiene hijos).
    /// CONCEPTO: Una hoja es un nodo que no tiene ni hijo izquierdo ni derecho.
    /// </summary>
    /// <returns>True si no tiene hijos, False si tiene al menos un hijo</returns>
    public bool IsLeaf()
    {
        return (leftChild == null && rightChild == null);
    }

    /// <summary>
    /// Obtiene la cantidad de hijos que tiene este nodo (0, 1 o 2).
    /// </summary>
    /// <returns>Número de hijos (0, 1 o 2)</returns>
    public int GetChildCount()
    {
        int count = 0;
        if (leftChild != null) count++;
        if (rightChild != null) count++;
        return count;
    }

    /// <summary>
    /// Genera una representación en texto de este nodo para debug.
    /// PARA PRINCIPIANTES: Este método ayuda a imprimir información del nodo en consola.
    /// </summary>
    /// <returns>String con información del nodo</returns>
    public override string ToString()
    {
        string parentValue = parentNode != null ? parentNode.nodeValue.ToString() : "ninguno";
        string leftValue = leftChild != null ? leftChild.nodeValue.ToString() : "ninguno";
        string rightValue = rightChild != null ? rightChild.nodeValue.ToString() : "ninguno";
        
        return $"Nodo[{nodeValue}] - Padre:{parentValue}, Izq:{leftValue}, Der:{rightValue}, Profundidad:{treeDepth}, Colocado:{isPlaced}";
    }

    // ============================================================
    // MÉTODOS DE UNITY (ciclo de vida del GameObject)
    // ============================================================

    /// <summary>
    /// Start se llama una vez cuando el objeto se activa en la escena.
    /// Por ahora está vacío porque la inicialización se hace con InitializeNode().
    /// </summary>
    void Start()
    {
        // NOTA: La inicialización se hace mediante InitializeNode() 
        // que será llamado por BSTTreeManager
    }

    /// <summary>
    /// Método de debug: se ejecuta en el Inspector cuando haces click en el componente.
    /// ÚTIL PARA PRINCIPIANTES: Puedes ver la información del nodo directamente en el Inspector.
    /// </summary>
    void OnValidate()
    {
        // Actualiza el nombre del GameObject para que sea más fácil identificarlo
        if (Application.isPlaying && nodeValue != 0)
        {
            gameObject.name = $"BSTNode_{nodeValue}";
        }
    }
}
