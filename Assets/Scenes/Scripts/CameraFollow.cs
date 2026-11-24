using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public float smoothSpeed = 5f;
    public Vector3 targetPosition;
    public float targetZoom = 10f;
    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        targetPosition = transform.position;
        if (cam != null) targetZoom = cam.orthographicSize;
    }

    void FixedUpdate()
    {
        transform.position = Vector3.Lerp(transform.position, targetPosition, smoothSpeed * Time.fixedDeltaTime);
        if (cam != null)
        {
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetZoom, smoothSpeed * Time.fixedDeltaTime);
        }
    }
}