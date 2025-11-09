using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;

public class BSTNodeCreator : MonoBehaviour
{
    [MenuItem("BST/Create Node Prefab")]
    public static void CreateBSTNodePrefab()
    {
        GameObject nodeObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        nodeObj.name = "BSTNode";
        
        Rigidbody rb = nodeObj.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        
        GameObject textObj = new GameObject("NumberText");
        textObj.transform.SetParent(nodeObj.transform);
        textObj.transform.localPosition = new Vector3(0, 0, -0.6f);
        textObj.transform.localRotation = Quaternion.Euler(0, 180, 0);
        textObj.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
        
        TextMesh textMesh = textObj.AddComponent<TextMesh>();
        textMesh.text = "50";
        textMesh.fontSize = 100;
        textMesh.color = Color.black;
        textMesh.anchor = TextAnchor.MiddleCenter;
        
        nodeObj.AddComponent<BSTNodeBehavior>();
        nodeObj.AddComponent<VRBSTNodeGrabbable>();
        
        Material defaultMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/NodeDefault.mat");
        if (defaultMat != null)
        {
            nodeObj.GetComponent<Renderer>().material = defaultMat;
        }
        
        string prefabPath = "Assets/Prefabs/BSTNode.prefab";
        PrefabUtility.SaveAsPrefabAsset(nodeObj, prefabPath);
        
        DestroyImmediate(nodeObj);
        
        Debug.Log("BSTNode prefab created successfully at " + prefabPath);
    }
}
#endif