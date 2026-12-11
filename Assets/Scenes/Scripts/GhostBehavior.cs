using UnityEngine;

public class GhostBehavior : MonoBehaviour
{
    public Transform[] waypoints;
    public float speed = 3f;
    public Transform respawnPoint;
    
    private Transform targetWaypoint;

    void Start()
    {
        PickNewRandomWaypoint();
    }

    void Update()
    {
        if (BattleManager.instance != null && BattleManager.instance.IsInCombat()) return;
        if (targetWaypoint == null) return;

        transform.position = Vector3.MoveTowards(transform.position, targetWaypoint.position, speed * Time.deltaTime);

        if (Vector3.Distance(transform.position, targetWaypoint.position) < 0.1f)
        {
            PickNewRandomWaypoint();
        }
    }

    void PickNewRandomWaypoint()
    {
        if (waypoints.Length > 0)
        {
            int randomIndex = Random.Range(0, waypoints.Length);
            targetWaypoint = waypoints[randomIndex];
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (BattleManager.instance != null && BattleManager.instance.ghostFightUnlocked)
            {
                BattleManager.instance.StartBattle(gameObject);
            }
            else
            {
                other.transform.position = respawnPoint.position;
            }
        }
    }
}