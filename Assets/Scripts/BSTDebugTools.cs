using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;

public class BSTDebugTools
{
    [MenuItem("BST/Debug Scene Configuration")]
    public static void DebugSceneConfiguration()
    {
        Debug.Log("=== BST SCENE DEBUG ===");
        
        GameObject playerController = GameObject.Find("PlayerController");
        if (playerController != null)
        {
            Debug.Log("✓ PlayerController found");
            
            PlayerBSTInteraction interaction = playerController.GetComponent<PlayerBSTInteraction>();
            Debug.Log("PlayerBSTInteraction: " + (interaction != null ? "✓ Present" : "✗ Missing"));
            
            SimpleNodeGrabber grabber = playerController.GetComponent<SimpleNodeGrabber>();
            Debug.Log("SimpleNodeGrabber: " + (grabber != null ? "✓ Present" : "✗ Missing"));
        }
        else
        {
            Debug.LogError("✗ PlayerController not found!");
        }
        
        BSTManager manager = Object.FindObjectOfType<BSTManager>();
        if (manager != null)
        {
            Debug.Log("✓ BSTManager found");
            Debug.Log("Node Prefab assigned: " + (manager.nodePrefab != null ? "✓ Yes" : "✗ No"));
        }
        else
        {
            Debug.LogError("✗ BSTManager not found!");
        }
        
        BSTNodeBehavior[] nodes = Object.FindObjectsOfType<BSTNodeBehavior>();
        Debug.Log($"BST Nodes in scene: {nodes.Length}");
        
        foreach (var node in nodes)
        {
            Debug.Log($"Node {node.value}: Position {node.transform.position}");
        }
        
        Camera[] cameras = Object.FindObjectsOfType<Camera>();
        Debug.Log($"Cameras in scene: {cameras.Length}");
        
        foreach (var cam in cameras)
        {
            Debug.Log($"Camera {cam.name}: Enabled {cam.enabled}, Active {cam.gameObject.activeInHierarchy}");
        }
    }
    
    [MenuItem("BST/Force Spawn Node")]
    public static void ForceSpawnNode()
    {
        BSTManager manager = Object.FindObjectOfType<BSTManager>();
        if (manager != null)
        {
            if (Application.isPlaying)
            {
                manager.SpawnNextNode();
                Debug.Log("Node spawned!");
            }
            else
            {
                Debug.Log("Must be in Play mode to spawn nodes");
            }
        }
        else
        {
            Debug.LogError("BSTManager not found!");
        }
    }
}
#endif