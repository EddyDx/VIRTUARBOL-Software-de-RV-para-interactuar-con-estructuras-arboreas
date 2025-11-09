using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BSTPrototypeSetup : MonoBehaviour
{
    [Header("Setup Instructions")]
    [TextArea(5, 10)]
    public string setupInstructions = @"BST Pototipo";

    [Header("Auto Setup")]
    public bool autoSetup = true;

    void Start()
    {
        if (autoSetup)
        {
            SetupScene();
        }
    }

    void SetupScene()
    {
        Debug.Log("Setting up BST Prototype Scene...");
        
        BSTManager bstManager = FindObjectOfType<BSTManager>();
        if (bstManager == null)
        {
            GameObject bstObj = new GameObject("BSTManager");
            bstManager = bstObj.AddComponent<BSTManager>();
        }

        AutoAssignAssets(bstManager);
        EnsureVRSetup();
        SetupPlayerInteraction();
        SetupBSTNodesForInteraction();
        
        Debug.Log("BST Prototype setup complete!");
    }
    
    void SetupPlayerInteraction()
    {
        GameObject playerController = GameObject.Find("PlayerController");
        if (playerController != null)
        {
            if (playerController.GetComponent<SimpleNodeGrabber>() == null)
            {
                playerController.AddComponent<SimpleNodeGrabber>();
                Debug.Log("Added SimpleNodeGrabber to PlayerController");
            }
            
            if (playerController.GetComponent<PlayerBSTInteraction>() == null)
            {
                playerController.AddComponent<PlayerBSTInteraction>();
                Debug.Log("Added PlayerBSTInteraction to PlayerController");
            }
        }
        else
        {
            Debug.LogWarning("PlayerController not found in scene!");
        }
    }
    
    void SetupBSTNodesForInteraction()
    {
        BSTNodeBehavior[] nodes = FindObjectsOfType<BSTNodeBehavior>();
        
        foreach (BSTNodeBehavior node in nodes)
        {
            if (node.GetComponent<VRBSTNodeGrabbable>() == null)
            {
                node.gameObject.AddComponent<VRBSTNodeGrabbable>();
            }
            
            Collider col = node.GetComponent<Collider>();
            if (col == null)
            {
                SphereCollider sphereCol = node.gameObject.AddComponent<SphereCollider>();
                sphereCol.radius = 0.6f;
            }
            
            try
            {
                node.gameObject.tag = "BSTNode";
            }
            catch (System.Exception)
            {
                Debug.LogWarning("BSTNode tag doesn't exist. Create it using BST > Create All Required Tags");
            }
        }
        
        Debug.Log($"Configured {nodes.Length} BST nodes for interaction");
    }

    void AutoAssignAssets(BSTManager bstManager)
    {
        if (bstManager.nodePrefab == null)
        {
            GameObject prefab = Resources.Load<GameObject>("BSTNode");
            if (prefab != null)
            {
                bstManager.nodePrefab = prefab;
                Debug.Log("Auto-assigned node prefab");
            }
        }

        if (bstManager.defaultMaterial == null)
        {
            Material mat = Resources.Load<Material>("NodeDefault");
            if (mat != null)
            {
                bstManager.defaultMaterial = mat;
                Debug.Log("Auto-assigned default material");
            }
        }

        if (bstManager.correctMaterial == null)
        {
            Material mat = Resources.Load<Material>("NodeCorrect");
            if (mat != null)
            {
                bstManager.correctMaterial = mat;
                Debug.Log("Auto-assigned correct material");
            }
        }

        if (bstManager.incorrectMaterial == null)
        {
            Material mat = Resources.Load<Material>("NodeIncorrect");
            if (mat != null)
            {
                bstManager.incorrectMaterial = mat;
                Debug.Log("Auto-assigned incorrect material");
            }
        }
    }

    void EnsureVRSetup()
    {
        if (FindObjectOfType<Camera>() == null)
        {
            Debug.LogWarning("No Camera found in scene. Make sure to add OVR CameraRig for VR functionality!");
        }

        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Debug.Log("Created EventSystem for UI");
        }
    }

    [ContextMenu("Manual Setup")]
    void ManualSetup()
    {
        SetupScene();
    }
    
    [ContextMenu("Create Required Tags")]
    void CreateRequiredTags()
    {
        #if UNITY_EDITOR
        TagCreator.CreateAllRequiredTags();
        #endif
    }
    
    [ContextMenu("Force Complete Setup")]
    void ForceCompleteSetup()
    {
        #if UNITY_EDITOR
        TagCreator.CreateAllRequiredTags();
        #endif
        
        SetupScene();
        
        Debug.Log("Complete BST setup finished!");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(10, 8, 10));
        
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(new Vector3(0, 5, 0), 0.5f);
        
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(new Vector3(-5, 8, 0), 0.5f);
    }
}