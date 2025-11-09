using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BSTSceneSetup : MonoBehaviour
{
    [Header("Auto-Setup")]
    public bool autoSetupOnStart = true;
    
    [Header("Components to Setup")]
    public GameObject playerController;
    public GameObject bstManager;
    
    void Start()
    {
        if (autoSetupOnStart)
        {
            StartCoroutine(SetupSceneAfterFrame());
        }
    }
    
    IEnumerator SetupSceneAfterFrame()
    {
        yield return null;
        
        SetupPlayerInteraction();
        SetupBSTNodes();
        SetupDropZones();
        
        Debug.Log("BST Scene setup completed!");
    }
    
    void SetupPlayerInteraction()
    {
        if (playerController == null)
        {
            playerController = GameObject.Find("PlayerController");
        }
        
        if (playerController != null)
        {
            PlayerBSTInteraction interaction = playerController.GetComponent<PlayerBSTInteraction>();
            if (interaction == null)
            {
                interaction = playerController.AddComponent<PlayerBSTInteraction>();
                Debug.Log("Added PlayerBSTInteraction to PlayerController");
            }
            
            if (interaction.leftHand == null || interaction.rightHand == null)
            {
                Debug.Log("Player interaction will auto-detect hand references");
            }
        }
        else
        {
            Debug.LogWarning("PlayerController not found in scene!");
        }
    }
    
    void SetupBSTNodes()
    {
        BSTNodeBehavior[] nodes = FindObjectsOfType<BSTNodeBehavior>();
        
        foreach (BSTNodeBehavior node in nodes)
        {
            if (node.GetComponent<VRBSTNodeGrabbable>() == null)
            {
                node.gameObject.AddComponent<VRBSTNodeGrabbable>();
                Debug.Log($"Added VRBSTNodeGrabbable to node {node.value}");
            }
            
            node.gameObject.layer = 0;
            
            if (node.GetComponent<Collider>() == null)
            {
                SphereCollider col = node.gameObject.AddComponent<SphereCollider>();
                col.radius = 0.6f;
                Debug.Log($"Added SphereCollider to node {node.value}");
            }
        }
        
        Debug.Log($"Configured {nodes.Length} BST nodes for VR interaction");
    }
    
    void SetupDropZones()
    {
        DropZone[] dropZones = FindObjectsOfType<DropZone>();
        
        foreach (DropZone dropZone in dropZones)
        {
            try
            {
                dropZone.gameObject.tag = "DropZone";
            }
            catch (UnityException)
            {
                Debug.LogWarning("DropZone tag doesn't exist. Please create it using BST > Create All Required Tags");
            }
            
            Collider col = dropZone.GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }
        
        Debug.Log($"Configured {dropZones.Length} drop zones");
    }
    
    [ContextMenu("Force Setup Scene")]
    public void ForceSetupScene()
    {
        SetupPlayerInteraction();
        SetupBSTNodes();
        SetupDropZones();
        Debug.Log("BST Scene force setup completed!");
    }
    
    [ContextMenu("Test Node Spawning")]
    public void TestNodeSpawning()
    {
        BSTManager manager = FindObjectOfType<BSTManager>();
        if (manager != null)
        {
            manager.SpawnNextNode();
            Debug.Log("Spawned test node");
        }
        else
        {
            Debug.LogWarning("BSTManager not found!");
        }
    }
}