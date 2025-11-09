using UnityEngine;
using UnityEditor;

public class BSTSceneSetupHelper : EditorWindow
{
    [MenuItem("BST Prototype/Setup Scene")]
    public static void SetupBSTScene()
    {
        GameObject bstManager = new GameObject("BSTManager");
        BSTManager manager = bstManager.AddComponent<BSTManager>();
        
        manager.nodePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BSTNode.prefab");
        manager.defaultMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/NodeDefault.mat");
        manager.correctMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/NodeCorrect.mat");
        manager.incorrectMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/NodeIncorrect.mat");
        
        manager.rootPosition = new Vector3(0, 2, 3);
        manager.spawnPosition = new Vector3(-3, 2, 1);
        
        Debug.Log("BSTManager created and configured!");
    }
}