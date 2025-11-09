
using UnityEngine;

public class DragAndDropRaycast : MonoBehaviour
{
    private Camera cam;
    private Rigidbody selectedRigidbody;
    private Vector3 offset;
    private bool isDragging = false;

    void Start()
    {
        cam = Camera.main;
    }

    void Update()    
    {
        Vector3 inputPos;
        bool inputStart = false;
        bool inputEnd = false;
        bool inputHold = false;

        // --- DETECCIÓN MULTIPLATAFORMA (Mouse + Touch) ---
        if (Application.isMobilePlatform)
        {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                inputPos = cam.ScreenToWorldPoint(new Vector3(touch.position.x, touch.position.y, cam.nearClipPlane + 1f));

                inputStart = touch.phase == TouchPhase.Began;
                inputHold = touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary;
                inputEnd = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
            }
            else return;
        }
        else
        {
            inputPos = Input.mousePosition;
            inputStart = Input.GetMouseButtonDown(0);
            inputHold = Input.GetMouseButton(0);
            inputEnd = Input.GetMouseButtonUp(0);
        }

        // --- INICIO DEL ARRASTRE ---
        if (inputStart)
        {
            Ray ray = cam.ScreenPointToRay(inputPos);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                Debug.Log("Hit object: " + hit.collider.name);
                selectedRigidbody = hit.collider.attachedRigidbody;
                if (selectedRigidbody != null)
                {
                    isDragging = true;
                    Vector3 hitPoint = hit.point;
                    offset = selectedRigidbody.transform.position - hitPoint;
                    selectedRigidbody.useGravity = false;
                }
            }
        }

        // --- DURANTE EL ARRASTRE ---
        if (isDragging && inputHold && selectedRigidbody != null)
        {
            Ray ray = cam.ScreenPointToRay(inputPos);
            Vector3 targetPos = ray.GetPoint(2.0f) + offset; // 2.0f = distancia desde la cámara
            selectedRigidbody.MovePosition(targetPos);
        }

        // --- FIN DEL ARRASTRE ---
        if (inputEnd)
        {
            if (selectedRigidbody != null)
            {
                selectedRigidbody.velocity = Vector3.zero;
                selectedRigidbody.useGravity = true;
                selectedRigidbody = null;
            }
            isDragging = false;
        }
    }
}
