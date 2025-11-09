using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

[System.Serializable]
public class BSTNode
{
    public int value;
    public GameObject nodeObject;
    public BSTNode left;
    public BSTNode right;
    public BSTNode parent;
    public Vector3 targetPosition;
    public bool isPlaced;

    public BSTNode(int val, GameObject obj)
    {
        value = val;
        nodeObject = obj;
        left = null;
        right = null;
        parent = null;
        isPlaced = false;
    }
}

public class BSTManager : MonoBehaviour
{
    [Header("BST Configuration")]
    public GameObject nodePrefab;
    public Material correctMaterial;
    public Material incorrectMaterial;
    public Material defaultMaterial;
    
    [Header("Tree Layout")]
    public Vector3 rootPosition = new Vector3(0, 5, 0);
    public float levelSpacing = 2.0f;
    public float horizontalSpacing = 3.0f;
    
    [Header("Game Settings")]
    public List<int> numbersToInsert = new List<int> { 50, 25, 75, 12, 37, 62, 87, 6, 18, 31 };
    public float spawnHeight = 8f;
    public Vector3 spawnPosition = new Vector3(-5, 8, 0);
    
    [Header("UI")]
    public TextMeshProUGUI instructionText;
    public TextMeshProUGUI scoreText;
    
    private BSTNode root;
    private int currentNumberIndex = 0;
    private GameObject currentNode;
    
    [Header("Game Stats")]
    public int correctPlacements = 0;
    public int totalAttempts = 0;
    
    private List<DropZone> dropZones = new List<DropZone>();
    private BSTTreeVisualizer treeVisualizer;

    void Start()
    {
        treeVisualizer = GetComponent<BSTTreeVisualizer>();
        if (treeVisualizer == null)
        {
            treeVisualizer = gameObject.AddComponent<BSTTreeVisualizer>();
        }
        
        if (nodePrefab == null)
        {
            Debug.LogError("Node Prefab not assigned in BSTManager!");
            return;
        }
        
        InitializeGame();
    }

    void InitializeGame()
    {
        CreateInitialTree();
        SpawnNextNode();
        UpdateUI();
    }

    void CreateInitialTree()
    {
        if (nodePrefab == null)
        {
            Debug.LogError("nodePrefab is null! Please assign BSTNode prefab in the inspector.");
            return;
        }
        
        GameObject rootObj = Instantiate(nodePrefab, rootPosition, Quaternion.identity);
        SetNodeText(rootObj, "50");
        rootObj.name = "Node_50";
        
        root = new BSTNode(50, rootObj);
        root.targetPosition = rootPosition;
        root.isPlaced = true;
        
        if (numbersToInsert.Count > 0)
        {
            numbersToInsert.RemoveAt(0);
        }
        
        CreateDropZones();
    }
    
    void SetNodeText(GameObject nodeObj, string text)
    {
        TextMesh textMesh = nodeObj.GetComponentInChildren<TextMesh>();
        if (textMesh != null)
        {
            textMesh.text = text;
            return;
        }
        
        TextMeshProUGUI textMeshPro = nodeObj.GetComponentInChildren<TextMeshProUGUI>();
        if (textMeshPro != null)
        {
            textMeshPro.text = text;
            return;
        }
        
        Debug.LogWarning("No TextMesh or TextMeshProUGUI found in " + nodeObj.name);
    }

    void CreateDropZones()
    {
        CreateDropZone(CalculateLeftChildPosition(root), root, true);
        CreateDropZone(CalculateRightChildPosition(root), root, false);
    }

    void CreateDropZone(Vector3 position, BSTNode parentNode, bool isLeftChild)
    {
        GameObject dropZoneObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dropZoneObj.name = $"DropZone_{parentNode.value}_{(isLeftChild ? "L" : "R")}";
        dropZoneObj.transform.position = position;
        dropZoneObj.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
        
        Renderer renderer = dropZoneObj.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = new Color(0, 1, 0, 0.3f);
        mat.SetFloat("_Mode", 3);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3000;
        renderer.material = mat;
        
        DropZone dropZone = dropZoneObj.AddComponent<DropZone>();
        dropZone.parentNode = parentNode;
        dropZone.isLeftChild = isLeftChild;
        dropZone.bstManager = this;
        
        dropZones.Add(dropZone);
    }

    Vector3 CalculateLeftChildPosition(BSTNode parent)
    {
        int level = GetNodeLevel(parent) + 1;
        float spacing = horizontalSpacing / Mathf.Pow(2, level - 1);
        return new Vector3(parent.targetPosition.x - spacing, 
                          parent.targetPosition.y - levelSpacing, 
                          parent.targetPosition.z);
    }

    Vector3 CalculateRightChildPosition(BSTNode parent)
    {
        int level = GetNodeLevel(parent) + 1;
        float spacing = horizontalSpacing / Mathf.Pow(2, level - 1);
        return new Vector3(parent.targetPosition.x + spacing, 
                          parent.targetPosition.y - levelSpacing, 
                          parent.targetPosition.z);
    }

    int GetNodeLevel(BSTNode node)
    {
        int level = 0;
        BSTNode current = node;
        while (current.parent != null)
        {
            level++;
            current = current.parent;
        }
        return level;
    }

    public void SpawnNextNode()
    {
        if (currentNumberIndex >= numbersToInsert.Count)
        {
            CompleteGame();
            return;
        }

        int numberToSpawn = numbersToInsert[currentNumberIndex];
        
        currentNode = Instantiate(nodePrefab, spawnPosition, Quaternion.identity);
        SetNodeText(currentNode, numberToSpawn.ToString());
        currentNode.name = $"Node_{numberToSpawn}";
        
        if (currentNode.GetComponent<Rigidbody>() == null)
            currentNode.AddComponent<Rigidbody>();
        
        BSTNodeBehavior nodeBehavior = currentNode.AddComponent<BSTNodeBehavior>();
        nodeBehavior.value = numberToSpawn;
        nodeBehavior.bstManager = this;
        
        UpdateInstructionText($"Place node {numberToSpawn} in the correct position in the BST");
    }

    public bool ValidateNodePlacement(int nodeValue, DropZone dropZone)
    {
        BSTNode parentNode = dropZone.parentNode;
        bool isLeftChild = dropZone.isLeftChild;
        
        bool isValidPlacement = false;
        
        if (isLeftChild && nodeValue < parentNode.value)
        {
            isValidPlacement = true;
        }
        else if (!isLeftChild && nodeValue > parentNode.value)
        {
            isValidPlacement = true;
        }
        
        return isValidPlacement;
    }

    public void PlaceNode(int nodeValue, DropZone dropZone)
    {
        totalAttempts++;
        
        if (ValidateNodePlacement(nodeValue, dropZone))
        {
            correctPlacements++;
            
            BSTNode newNode = new BSTNode(nodeValue, currentNode);
            newNode.parent = dropZone.parentNode;
            newNode.targetPosition = dropZone.transform.position;
            newNode.isPlaced = true;
            
            if (dropZone.isLeftChild)
            {
                dropZone.parentNode.left = newNode;
            }
            else
            {
                dropZone.parentNode.right = newNode;
            }
            
            currentNode.transform.position = dropZone.transform.position;
            
            dropZones.Remove(dropZone);
            Destroy(dropZone.gameObject);
            
            CreateDropZone(CalculateLeftChildPosition(newNode), newNode, true);
            CreateDropZone(CalculateRightChildPosition(newNode), newNode, false);
            
            if (treeVisualizer != null)
            {
                treeVisualizer.OnTreeStructureChanged(root);
            }
            
            ShowCorrectFeedback();
            
            currentNumberIndex++;
            Invoke(nameof(SpawnNextNode), 1.5f);
        }
        else
        {
            ShowIncorrectFeedback();
            StartCoroutine(ReturnNodeToSpawn());
        }
        
        UpdateUI();
    }

    IEnumerator ReturnNodeToSpawn()
    {
        Vector3 startPos = currentNode.transform.position;
        float duration = 1.0f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            currentNode.transform.position = Vector3.Lerp(startPos, spawnPosition, t);
            yield return null;
        }
    }

    void ShowCorrectFeedback()
    {
        StartCoroutine(FlashNodeColor(correctMaterial));
        UpdateInstructionText("Correct! Well done!");
    }

    void ShowIncorrectFeedback()
    {
        StartCoroutine(FlashNodeColor(incorrectMaterial));
        UpdateInstructionText("Incorrect placement. Remember BST rules: left < parent < right");
    }

    IEnumerator FlashNodeColor(Material flashMaterial)
    {
        Renderer nodeRenderer = currentNode.GetComponent<Renderer>();
        Material originalMaterial = nodeRenderer.material;
        
        nodeRenderer.material = flashMaterial;
        yield return new WaitForSeconds(0.5f);
        nodeRenderer.material = originalMaterial;
    }

    void CompleteGame()
    {
        UpdateInstructionText($"Congratulations! BST completed. Score: {correctPlacements}/{totalAttempts}");
        
        foreach (DropZone dropZone in dropZones)
        {
            if (dropZone != null)
                Destroy(dropZone.gameObject);
        }
        dropZones.Clear();
    }

    void UpdateInstructionText(string text)
    {
        if (instructionText != null)
            instructionText.text = text;
    }

    void UpdateUI()
    {
        if (scoreText != null)
            scoreText.text = $"Score: {correctPlacements}/{totalAttempts}";
    }

    void OnDrawGizmosSelected()
    {
        if (root != null)
        {
            DrawTreeConnections(root);
        }
    }

    void DrawTreeConnections(BSTNode node)
    {
        if (node == null || node.nodeObject == null) return;
        
        Gizmos.color = Color.yellow;
        
        if (node.left != null && node.left.nodeObject != null)
        {
            Gizmos.DrawLine(node.nodeObject.transform.position, node.left.nodeObject.transform.position);
            DrawTreeConnections(node.left);
        }
        
        if (node.right != null && node.right.nodeObject != null)
        {
            Gizmos.DrawLine(node.nodeObject.transform.position, node.right.nodeObject.transform.position);
            DrawTreeConnections(node.right);
        }
    }
}