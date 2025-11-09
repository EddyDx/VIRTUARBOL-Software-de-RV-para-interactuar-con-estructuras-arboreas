using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerBSTInteraction : MonoBehaviour
{
    [Header("Hand References")]
    public Transform leftHand;
    public Transform rightHand;
    
    [Header("Interaction Settings")]
    public float grabDistance = 1.0f;
    public LayerMask grabbableLayer = -1;
    
    private BSTNodeBehavior currentLeftGrab;
    private BSTNodeBehavior currentRightGrab;
    private OVRPlayerController ovrPlayerController;
    
    void Start()
    {
        if (leftHand == null || rightHand == null)
        {
            AutoDetectHandReferences();
        }
        
        ovrPlayerController = FindObjectOfType<OVRPlayerController>();
        
        Debug.Log("PlayerBSTInteraction initialized. Left hand: " + (leftHand != null ? "OK" : "MISSING") + 
                  ", Right hand: " + (rightHand != null ? "OK" : "MISSING"));
    }
    
    void AutoDetectHandReferences()
    {
        Transform[] allTransforms = GetComponentsInChildren<Transform>();
        
        foreach (Transform t in allTransforms)
        {
            if (t.name.Contains("LeftControllerAnchor"))
            {
                leftHand = t;
                Debug.Log("Left hand found: " + t.name);
            }
            else if (t.name.Contains("RightControllerAnchor"))
            {
                rightHand = t;
                Debug.Log("Right hand found: " + t.name);
            }
        }
        
        if (leftHand == null || rightHand == null)
        {
            foreach (Transform t in allTransforms)
            {
                if (t.name.Contains("LeftHand") && leftHand == null)
                {
                    leftHand = t;
                }
                else if (t.name.Contains("RightHand") && rightHand == null)
                {
                    rightHand = t;
                }
            }
        }
    }
    
    void Update()
    {
        HandleGrabInput();
        HandleMouseGrabbing();
    }
    
    void HandleGrabInput()
    {
        bool leftTrigger = OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.LTouch);
        bool rightTrigger = OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
        
        if (leftTrigger && currentLeftGrab == null)
        {
            TryGrabWithHand(leftHand, ref currentLeftGrab);
        }
        else if (!leftTrigger && currentLeftGrab != null)
        {
            ReleaseGrab(ref currentLeftGrab);
        }
        
        if (rightTrigger && currentRightGrab == null)
        {
            TryGrabWithHand(rightHand, ref currentRightGrab);
        }
        else if (!rightTrigger && currentRightGrab != null)
        {
            ReleaseGrab(ref currentRightGrab);
        }
        
        if (currentLeftGrab != null)
        {
            UpdateGrabbedObject(currentLeftGrab, leftHand);
        }
        
        if (currentRightGrab != null)
        {
            UpdateGrabbedObject(currentRightGrab, rightHand);
        }
    }
    
    void HandleMouseGrabbing()
    {
        if (Input.GetMouseButtonDown(0) && currentLeftGrab == null && currentRightGrab == null)
        {
            Camera currentCamera = Camera.main;
            if (currentCamera == null)
            {
                currentCamera = FindObjectOfType<Camera>();
            }
            
            if (currentCamera != null)
            {
                Ray ray = currentCamera.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                
                if (Physics.Raycast(ray, out hit, 10f))
                {
                    BSTNodeBehavior node = hit.collider.GetComponent<BSTNodeBehavior>();
                    if (node != null)
                    {
                        currentRightGrab = node;
                        node.OnGrabBegin();
                        
                        Debug.Log($"Mouse grabbed node: {node.value}");
                    }
                }
            }
        }
        
        if (Input.GetMouseButtonUp(0) && currentRightGrab != null)
        {
            ReleaseGrab(ref currentRightGrab);
        }
        
        if (currentRightGrab != null && Input.GetMouseButton(0))
        {
            Camera currentCamera = Camera.main;
            if (currentCamera == null)
            {
                currentCamera = FindObjectOfType<Camera>();
            }
            
            if (currentCamera != null)
            {
                UpdateGrabbedObjectMouse(currentRightGrab, currentCamera);
            }
        }
    }
    
    void TryGrabWithHand(Transform hand, ref BSTNodeBehavior grabbedNode)
    {
        if (hand == null) return;
        
        Collider[] nearbyObjects = Physics.OverlapSphere(hand.position, grabDistance, grabbableLayer);
        
        float closestDistance = float.MaxValue;
        BSTNodeBehavior closestNode = null;
        
        foreach (Collider col in nearbyObjects)
        {
            BSTNodeBehavior node = col.GetComponent<BSTNodeBehavior>();
            if (node != null)
            {
                float distance = Vector3.Distance(hand.position, col.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestNode = node;
                }
            }
        }
        
        if (closestNode != null)
        {
            grabbedNode = closestNode;
            grabbedNode.OnGrabBegin();
            
            if (hand == leftHand)
            {
                OVRInput.SetControllerVibration(0.1f, 0.1f, OVRInput.Controller.LTouch);
            }
            else
            {
                OVRInput.SetControllerVibration(0.1f, 0.1f, OVRInput.Controller.RTouch);
            }
            
            Debug.Log($"Grabbed node: {closestNode.value} with {(hand == leftHand ? "left" : "right")} hand");
        }
    }
    
    void ReleaseGrab(ref BSTNodeBehavior grabbedNode)
    {
        if (grabbedNode != null)
        {
            Debug.Log($"Released node: {grabbedNode.value}");
            grabbedNode.OnGrabEnd();
            grabbedNode = null;
        }
    }
    
    void UpdateGrabbedObject(BSTNodeBehavior node, Transform hand)
    {
        if (node != null && hand != null)
        {
            Vector3 targetPosition = hand.position + hand.forward * 0.1f;
            node.transform.position = Vector3.Lerp(node.transform.position, targetPosition, Time.deltaTime * 10f);
            node.transform.rotation = Quaternion.identity;
        }
    }
    
    void UpdateGrabbedObjectMouse(BSTNodeBehavior node, Camera camera)
    {
        if (node != null && camera != null)
        {
            Vector3 mousePos = Input.mousePosition;
            mousePos.z = Vector3.Distance(camera.transform.position, node.transform.position);
            
            Vector3 worldPosition = camera.ScreenToWorldPoint(mousePos);
            
            node.transform.position = Vector3.Lerp(node.transform.position, worldPosition, Time.deltaTime * 8f);
            node.transform.rotation = Quaternion.identity;
        }
    }
    
    void OnDrawGizmos()
    {
        if (leftHand != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(leftHand.position, grabDistance);
        }
        
        if (rightHand != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(rightHand.position, grabDistance);
        }
    }
}