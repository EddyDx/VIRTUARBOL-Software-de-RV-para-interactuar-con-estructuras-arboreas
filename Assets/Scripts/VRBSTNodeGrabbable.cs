using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VRBSTNodeGrabbable : MonoBehaviour
{
    private BSTNodeBehavior nodeScript;
    private bool isGrabbed = false;
    private Transform originalParent;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Transform grabberHand;
    
    void Start()
    {
        nodeScript = GetComponent<BSTNodeBehavior>();
        originalParent = transform.parent;
        originalPosition = transform.localPosition;
        originalRotation = transform.localRotation;
        SetupOVRGrabbable();
    }
    
    void SetupOVRGrabbable()
    {
        if (GetComponent<Rigidbody>() == null)
        {
            Rigidbody rb = gameObject.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
        }
        
        gameObject.layer = LayerMask.NameToLayer("Default");
        
        if (GetComponent<Collider>() == null)
        {
            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.radius = 0.6f;
        }
    }
    
    // esta funcion se llama cuando el jugador agarra el nodo con el mando
    public void GrabBegin(Transform grabber)
    {
        isGrabbed = true;
        grabberHand = grabber;
        
        if (nodeScript != null)
        {
            nodeScript.OnGrabBegin();
        }
        
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }
    }
    
    // esta funcion se llama cuando el jugador suelta el nodo
    public void GrabEnd()
    {
        isGrabbed = false;
        grabberHand = null;
        
        if (nodeScript != null)
        {
            nodeScript.OnGrabEnd();
        }
        
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = false;
        }
    }
    
    void Update()
    {
        // esta funcion hace que el nodo siga al mando
        if (isGrabbed && grabberHand != null)
        {
            transform.position = grabberHand.position;
            transform.rotation = Quaternion.identity;
        }
        
        HandleMouseInteraction();
        
        if (transform.position.y < -2f)
        {
            ResetToOriginalPosition();
        }
    }
    
    void HandleMouseInteraction()
    {
        if (Input.GetMouseButtonDown(0) && !isGrabbed)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            
            if (Physics.Raycast(ray, out hit) && hit.collider.gameObject == gameObject)
            {
                isGrabbed = true;
                if (nodeScript != null)
                {
                    nodeScript.OnGrabBegin();
                }
            }
        }
        
        if (Input.GetMouseButtonUp(0) && isGrabbed)
        {
            isGrabbed = false;
            if (nodeScript != null)
            {
                nodeScript.OnGrabEnd();
            }
        }
        
        if (isGrabbed && Input.GetMouseButton(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            Plane plane = new Plane(Vector3.up, transform.position);
            
            if (plane.Raycast(ray, out float distance))
            {
                Vector3 point = ray.GetPoint(distance);
                transform.position = new Vector3(point.x, transform.position.y, point.z);
            }
        }
    }
    
    public void ResetToOriginalPosition()
    {
        transform.position = originalPosition;
        transform.rotation = originalRotation;
        
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<DropZone>() != null && isGrabbed)
        {
            TriggerHapticFeedback(0.1f, 0.1f);
        }
    }
    
    void TriggerHapticFeedback(float frequency, float amplitude)
    {
        if (grabberHand != null)
        {
            Debug.Log($"Haptic feedback triggered: {frequency}, {amplitude}");
        }
    }
}