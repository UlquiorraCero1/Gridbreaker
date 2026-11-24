using UnityEngine;
using System.Collections.Generic;

public class RoomTrigger : MonoBehaviour
{
    public Transform roomCenter;
    public float roomZoom = 10f;
    private CameraFollow camControl;
    private static List<RoomTrigger> allRooms = new List<RoomTrigger>();

    void Awake()
    {
        if (!allRooms.Contains(this)) allRooms.Add(this);
    }

    void OnDestroy()
    {
        allRooms.Remove(this);
    }

    void Start()
    {
        camControl = Camera.main.GetComponent<CameraFollow>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (camControl == null) camControl = Camera.main.GetComponent<CameraFollow>();
            camControl.targetPosition = new Vector3(roomCenter.position.x, roomCenter.position.y, camControl.transform.position.z);
            camControl.targetZoom = roomZoom;
            ShowOnlyThisRoom();
        }
    }

    void ShowOnlyThisRoom()
    {
        foreach (RoomTrigger room in allRooms)
        {
            if (room != null && room.transform.parent != null)
            {
                bool isCurrent = (room == this);
                SpriteRenderer[] sprites = room.transform.parent.GetComponentsInChildren<SpriteRenderer>();
                foreach (SpriteRenderer sr in sprites)
                {
                    sr.enabled = isCurrent;
                }
            }
        }
    }
}