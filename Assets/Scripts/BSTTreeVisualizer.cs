using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BSTTreeVisualizer : MonoBehaviour
{
    [Header("Line Settings")]
    public Material lineMaterial;
    public float lineWidth = 0.05f;
    public Color lineColor = Color.yellow;
    
    private Dictionary<BSTNode, List<LineRenderer>> nodeLines = new Dictionary<BSTNode, List<LineRenderer>>();
    private BSTManager bstManager;

    void Start()
    {
        bstManager = GetComponent<BSTManager>();
        
        if (lineMaterial == null)
        {
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
            lineMaterial.color = lineColor;
        }
    }

    // esta funcion actualiza las lineas del arbol cuando cambia la estructura
    public void UpdateTreeVisualization(BSTNode root)
    {
        ClearAllLines();
        
        if (root != null)
        {
            DrawNodeConnections(root);
        }
    }

    void DrawNodeConnections(BSTNode node)
    {
        if (node == null || node.nodeObject == null) return;

        List<LineRenderer> lines = new List<LineRenderer>();
        
        if (node.left != null && node.left.nodeObject != null)
        {
            LineRenderer leftLine = CreateLine(node.nodeObject.transform.position, 
                                             node.left.nodeObject.transform.position);
            lines.Add(leftLine);
            DrawNodeConnections(node.left);
        }
        
        if (node.right != null && node.right.nodeObject != null)
        {
            LineRenderer rightLine = CreateLine(node.nodeObject.transform.position, 
                                              node.right.nodeObject.transform.position);
            lines.Add(rightLine);
            DrawNodeConnections(node.right);
        }
        
        nodeLines[node] = lines;
    }

    LineRenderer CreateLine(Vector3 start, Vector3 end)
    {
        GameObject lineObj = new GameObject("TreeConnection");
        lineObj.transform.SetParent(transform);
        
        LineRenderer line = lineObj.AddComponent<LineRenderer>();
        line.material = lineMaterial;
        line.material.color = lineColor;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.positionCount = 2;
        line.useWorldSpace = true;
        
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        
        line.sortingOrder = -1;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        
        return line;
    }

    public void UpdateConnectionLines(BSTNode node)
    {
        if (node != null && nodeLines.ContainsKey(node))
        {
            List<LineRenderer> lines = nodeLines[node];
            
            foreach (LineRenderer line in lines)
            {
                if (line != null)
                {
                }
            }
        }
    }

    void ClearAllLines()
    {
        foreach (var nodeLinePair in nodeLines)
        {
            foreach (LineRenderer line in nodeLinePair.Value)
            {
                if (line != null)
                {
                    DestroyImmediate(line.gameObject);
                }
            }
        }
        nodeLines.Clear();
    }

    public void OnTreeStructureChanged(BSTNode root)
    {
        StartCoroutine(UpdateVisualizationDelayed(root));
    }

    IEnumerator UpdateVisualizationDelayed(BSTNode root)
    {
        yield return null;
        UpdateTreeVisualization(root);
    }

    void OnDestroy()
    {
        ClearAllLines();
    }
}