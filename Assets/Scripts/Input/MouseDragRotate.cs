using UnityEngine;
using UnityEngine.EventSystems;

public class MouseDragRotate : MonoBehaviour
{
    [SerializeField] private float rotateSpeed = 800;

    private bool draggingView;

    private void Update()
    {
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

    private void OnDisable() => draggingView = false;

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) { draggingView = false; }
    }
}
