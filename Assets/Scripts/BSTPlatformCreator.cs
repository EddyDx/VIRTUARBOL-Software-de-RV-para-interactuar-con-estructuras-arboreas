using UnityEngine;

public class BSTPlatformCreator : MonoBehaviour
{
    [ContextMenu("Create BST Platform")]
    public void CreatePlatform()
    {
        GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
        platform.name = "BST Platform";
        platform.transform.position = new Vector3(0, -0.5f, 2);
        platform.transform.localScale = new Vector3(10, 1, 8);
        
        Renderer renderer = platform.GetComponent<Renderer>();
        Material platformMat = new Material(Shader.Find("Standard"));
        platformMat.color = new Color(0.6f, 0.6f, 0.6f, 1f);
        renderer.material = platformMat;
        
        GameObject spawnArea = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        spawnArea.name = "Spawn Area Indicator";
        spawnArea.transform.position = new Vector3(-3, 0.1f, 1);
        spawnArea.transform.localScale = new Vector3(1, 0.1f, 1);
        
        Renderer spawnRenderer = spawnArea.GetComponent<Renderer>();
        Material spawnMat = new Material(Shader.Find("Standard"));
        spawnMat.color = new Color(1f, 1f, 0f, 0.5f);
        spawnRenderer.material = spawnMat;
        
        GameObject treeArea = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        treeArea.name = "Tree Area Indicator";
        treeArea.transform.position = new Vector3(0, 0.1f, 3);
        treeArea.transform.localScale = new Vector3(6, 0.1f, 6);
        
        Renderer treeRenderer = treeArea.GetComponent<Renderer>();
        Material treeMat = new Material(Shader.Find("Standard"));
        treeMat.color = new Color(0f, 1f, 0f, 0.3f);
        treeRenderer.material = treeMat;
        
        Debug.Log("BST Platform created successfully!");
    }
}