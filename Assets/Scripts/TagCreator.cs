using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;

public class TagCreator
{
    [MenuItem("BST/Create All Required Tags")]
    public static void CreateAllRequiredTags()
    {
        CreateTag("BSTNode");
        CreateTag("DropZone");
        Debug.Log("All BST tags created successfully!");
    }
    
    private static void CreateTag(string tagName)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProp = tagManager.FindProperty("tags");
        
        bool tagExists = false;
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName)
            {
                tagExists = true;
                break;
            }
        }
        
        if (!tagExists)
        {
            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            SerializedProperty newTagProp = tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1);
            newTagProp.stringValue = tagName;
            tagManager.ApplyModifiedProperties();
            
            Debug.Log($"Tag '{tagName}' created successfully!");
        }
        else
        {
            Debug.Log($"Tag '{tagName}' already exists.");
        }
    }
}
#endif