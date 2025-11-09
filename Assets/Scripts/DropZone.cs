using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DropZone : MonoBehaviour
{
    [HideInInspector]
    public BSTNode parentNode;
    [HideInInspector]
    public bool isLeftChild;
    [HideInInspector]
    public BSTManager bstManager;

    private Renderer zoneRenderer;
    private Material originalMaterial;
    private Material validMaterial;
    private Material invalidMaterial;

    void Start()
    {
        SetupDropZone();
    }

    void SetupDropZone()
    {
        zoneRenderer = GetComponent<Renderer>();
        originalMaterial = zoneRenderer.material;
        
        validMaterial = new Material(Shader.Find("Standard"));
        validMaterial.color = new Color(0, 1, 0, 0.5f);
        SetupTransparentMaterial(validMaterial);
        
        invalidMaterial = new Material(Shader.Find("Standard"));
        invalidMaterial.color = new Color(1, 0, 0, 0.5f);
        SetupTransparentMaterial(invalidMaterial);
        
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
        
        gameObject.tag = "DropZone";
    }

    void SetupTransparentMaterial(Material mat)
    {
        mat.SetFloat("_Mode", 3);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3000;
    }

    // esta funcion inicia el color si el nodo es correcto
    public void ShowValidFeedback()
    {
        if (zoneRenderer != null && validMaterial != null)
        {
            zoneRenderer.material = validMaterial;
            transform.localScale = Vector3.one * 0.6f;
        }
    }

    // esta funcion inicia el color si el nodo es incorrecto
    public void ShowInvalidFeedback()
    {
        if (zoneRenderer != null && invalidMaterial != null)
        {
            zoneRenderer.material = invalidMaterial;
            transform.localScale = Vector3.one * 0.6f;
        }
    }

    public void HideFeedback()
    {
        if (zoneRenderer != null && originalMaterial != null)
        {
            zoneRenderer.material = originalMaterial;
            transform.localScale = Vector3.one * 0.5f;
        }
    }

    void OnTriggerStay(Collider other)
    {
        BSTNodeBehavior node = other.GetComponent<BSTNodeBehavior>();
        if (node != null)
        {
            if (bstManager.ValidateNodePlacement(node.value, this))
            {
                ShowValidFeedback();
            }
            else
            {
                ShowInvalidFeedback();
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        BSTNodeBehavior node = other.GetComponent<BSTNodeBehavior>();
        if (node != null)
        {
            HideFeedback();
        }
    }

    void OnDrawGizmos()
    {
        if (parentNode != null)
        {
            Gizmos.color = isLeftChild ? Color.blue : Color.red;
            Gizmos.DrawWireSphere(transform.position, 0.3f);
            
            if (parentNode.nodeObject != null)
            {
                Gizmos.color = Color.gray;
                Gizmos.DrawLine(transform.position, parentNode.nodeObject.transform.position);
            }
        }
    }
}