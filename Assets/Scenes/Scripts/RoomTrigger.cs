using UnityEngine;

public class RoomTrigger : MonoBehaviour
{
    public Transform roomCenter;
    private CameraFollow camControl;

    void Start()
    {
        camControl = Camera.main.GetComponent<CameraFollow>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            camControl.targetPosition = new Vector3(roomCenter.position.x, roomCenter.position.y, camControl.transform.position.z);
        }
    }
}