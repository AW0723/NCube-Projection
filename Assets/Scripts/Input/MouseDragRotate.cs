using UnityEngine;
using UnityEngine.EventSystems;

public class MouseDragRotate : MonoBehaviour
{
    [SerializeField] private float rotateSpeed = 800;
    [SerializeField] private Camera viewCamera;
    [SerializeField] private float touchRotateSpeed = 0.2f;
    [SerializeField] private float pinchZoomSpeed = 0.01f;

    private bool draggingView;
    private int orbitFinger = -1;
    private bool pinching;

    private void Update()
    {
        if (Input.touchCount > 0)
        {
            HandleTouch();
            return;
        }
        orbitFinger = -1;
        pinching = false;
        if (Input.GetMouseButtonDown(1))
        {
            draggingView = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
        }
        if (!Input.GetMouseButton(1)) { draggingView = false; }
        if (draggingView)
        {
            float xRotation = Input.GetAxis("Mouse X") * rotateSpeed;
            float yRotation = Input.GetAxis("Mouse Y") * rotateSpeed;
            transform.RotateAround(transform.position, Vector3.up, xRotation);
            transform.RotateAround(transform.position, transform.right, -yRotation);
        }
    }

    private void HandleTouch()
    {
        draggingView = false;
        if (Input.touchCount >= 2)
        {
            orbitFinger = -1;
            Touch first = Input.GetTouch(0);
            Touch second = Input.GetTouch(1);
            bool overUi = EventSystem.current != null &&
                (EventSystem.current.IsPointerOverGameObject(first.fingerId) ||
                 EventSystem.current.IsPointerOverGameObject(second.fingerId));
            if (!overUi && first.phase != TouchPhase.Began && second.phase != TouchPhase.Began)
            {
                float currentDistance = Vector2.Distance(first.position, second.position);
                float previousDistance = Vector2.Distance(first.position - first.deltaPosition,
                    second.position - second.deltaPosition);
                if (pinching) { Zoom((currentDistance - previousDistance) * pinchZoomSpeed); }
                pinching = true;
            }
            else { pinching = false; }
            return;
        }

        pinching = false;
        Touch touch = Input.GetTouch(0);
        if (touch.phase == TouchPhase.Began)
        {
            orbitFinger = EventSystem.current == null ||
                !EventSystem.current.IsPointerOverGameObject(touch.fingerId) ? touch.fingerId : -1;
        }
        if (orbitFinger == touch.fingerId && touch.phase == TouchPhase.Moved)
        {
            float scale = touchRotateSpeed * 360f / Mathf.Max(1, Screen.width);
            transform.RotateAround(transform.position, Vector3.up, touch.deltaPosition.x * scale);
            transform.RotateAround(transform.position, transform.right, -touch.deltaPosition.y * scale);
        }
        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) { orbitFinger = -1; }
    }

    private void Zoom(float amount)
    {
        if (viewCamera == null) { return; }
        Vector3 position = viewCamera.transform.localPosition + Vector3.forward * amount;
        if (position.z < -2) { viewCamera.transform.localPosition = position; }
    }

    private void OnDisable()
    {
        draggingView = false;
        orbitFinger = -1;
        pinching = false;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) { OnDisable(); }
    }
}
