using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BSTNodeBehavior : MonoBehaviour
{
    [HideInInspector]
    public int value;
    [HideInInspector]
    public BSTManager bstManager;
    
    private bool isDragging = false;
    private bool isPlaced = false;
    private Vector3 originalPosition;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        originalPosition = transform.position;
        SetupForVR();
    }

    void SetupForVR()
    {
        if (GetComponent<Collider>() == null)
        {
            SphereCollider collider = gameObject.AddComponent<SphereCollider>();
            collider.isTrigger = false;
        }
        
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        
        try
        {
            gameObject.tag = "BSTNode";
        }
        catch (UnityException)
        {
            Debug.LogWarning("BSTNode tag doesn't exist. Creating it...");
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<DropZone>() != null && !isPlaced)
        {
            DropZone dropZone = other.GetComponent<DropZone>();
            
            if (bstManager.ValidateNodePlacement(value, dropZone))
            {
                dropZone.ShowValidFeedback();
            }
            else
            {
                dropZone.ShowInvalidFeedback();
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<DropZone>() != null)
        {
            DropZone dropZone = other.GetComponent<DropZone>();
            dropZone.HideFeedback();
        }
    }

    // esta funcion comprueba si se esta colocando el nodo en una zona valida
    public void TryPlaceInDropZone(DropZone dropZone)
    {
        if (!isPlaced)
        {
            bstManager.PlaceNode(value, dropZone);
            isPlaced = true;
        }
    }

    // esta funcion se llama cuando el jugador agarra el nodo
    public void OnGrabBegin()
    {
        isDragging = true;
        rb.useGravity = false;
        rb.isKinematic = false;
    }

    // esta funcion se llama cuando el jugador suelta el nodo
    public void OnGrabEnd()
    {
        isDragging = false;
        rb.useGravity = false;
        CheckForDropZone();
    }

    void CheckForDropZone()
    {
        Collider[] overlapping = Physics.OverlapSphere(transform.position, 0.5f);
        
        foreach (Collider col in overlapping)
        {
            DropZone dropZone = col.GetComponent<DropZone>();
            if (dropZone != null && !isPlaced)
            {
                TryPlaceInDropZone(dropZone);
                return;
            }
        }
    }

    void Update()
    {
        transform.rotation = Quaternion.identity;
        
        if (transform.position.y < -5f)
        {
            transform.position = originalPosition;
        }
    }
}