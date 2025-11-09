using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimpleNodeGrabber : MonoBehaviour
{
    private Camera playerCamera;
    private GameObject draggedObject;
    private Vector3 offset;
    private BSTNodeBehavior nodeBehavior;

    void Start()
    {
        playerCamera = Camera.main;
        if (playerCamera == null)
        {
            Camera[] cameras = FindObjectsOfType<Camera>();
            foreach (Camera cam in cameras)
            {
                if (cam.enabled && cam.gameObject.activeInHierarchy)
                {
                    playerCamera = cam;
                    break;
                }
            }
        }
        
        if (playerCamera != null)
        {
            Debug.Log($"SimpleNodeGrabber using camera: {playerCamera.name}");
        }
        else
        {
            Debug.LogWarning("No active camera found for SimpleNodeGrabber!");
        }
    }

    void Update()
    {
        HandleMouseDrag();
    }

    void HandleMouseDrag()
    {
        if (Input.GetMouseButtonDown(0))
        {
            StartDrag();
        }

        if (Input.GetMouseButton(0) && draggedObject != null)
        {
            ContinueDrag();
        }

        if (Input.GetMouseButtonUp(0))
        {
            EndDrag();
        }
    }

    void StartDrag()
    {
        if (playerCamera == null) return;
        
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        Debug.DrawRay(ray.origin, ray.direction * 20f, Color.red, 1f);

        if (Physics.Raycast(ray, out hit, 20f))
        {
            GameObject hitObject = hit.collider.gameObject;
            Debug.Log($"Hit object: {hitObject.name} at {hit.point}");
            
            BSTNodeBehavior nodeScript = hitObject.GetComponent<BSTNodeBehavior>();
            if (nodeScript != null)
            {
                draggedObject = hitObject;
                nodeBehavior = nodeScript;
                
                Vector3 worldPosition = playerCamera.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, Vector3.Distance(playerCamera.transform.position, hitObject.transform.position)));
                offset = hitObject.transform.position - worldPosition;
                
                nodeScript.OnGrabBegin();
                
                Debug.Log($"Grabbed node with value: {nodeScript.value}");
                
                Rigidbody rb = hitObject.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true;
                }
            }
            else
            {
                Debug.Log($"Object {hitObject.name} is not a BST node");
            }
        }
        else
        {
            Debug.Log("No object hit by raycast");
        }
    }

    void ContinueDrag()
    {
        if (draggedObject != null && playerCamera != null)
        {
            Vector3 mouseWorldPosition = playerCamera.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, Vector3.Distance(playerCamera.transform.position, draggedObject.transform.position)));
            
            draggedObject.transform.position = mouseWorldPosition + offset;
        }
    }

    void EndDrag()
    {
        if (draggedObject != null)
        {
            Debug.Log($"Released node with value: {nodeBehavior.value}");
            
            Rigidbody rb = draggedObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
            }
            
            if (nodeBehavior != null)
            {
                nodeBehavior.OnGrabEnd();
            }
            
            draggedObject = null;
            nodeBehavior = null;
        }
    }

    void OnGUI()
    {
        if (draggedObject != null)
        {
            GUIStyle style = new GUIStyle();
            style.fontSize = 20;
            style.normal.textColor = Color.yellow;
            
            GUI.Label(new Rect(10, 50, 300, 30), $"Dragging node: {nodeBehavior.value}", style);
            GUI.Label(new Rect(10, 80, 300, 30), "Drag to green drop zone!", style);
        }
    }
}