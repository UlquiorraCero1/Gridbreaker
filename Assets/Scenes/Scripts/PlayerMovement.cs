using UnityEngine;
using System.Collections;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    private Rigidbody2D rb;
    private Vector2 movement;
    
    public bool hasKey = false;
    private GameObject nearbyInteractable;

    public GameObject combatUI;
    public CanvasGroup demoEndScreen;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (combatUI != null) combatUI.SetActive(false);
        if (demoEndScreen != null)
        {
            demoEndScreen.alpha = 0;
            demoEndScreen.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (combatUI != null && combatUI.activeSelf) return;
        if (demoEndScreen != null && demoEndScreen.gameObject.activeSelf) return;

        movement.x = Input.GetAxisRaw("Horizontal");
        movement.y = Input.GetAxisRaw("Vertical");

        if (Input.GetKeyDown(KeyCode.Space) && nearbyInteractable != null)
        {
            if (nearbyInteractable.CompareTag("Key"))
            {
                hasKey = true;
                Destroy(nearbyInteractable);
                nearbyInteractable = null;
            }
            else if (nearbyInteractable.CompareTag("LockedDoor"))
            {
                if (hasKey)
                {
                    Destroy(nearbyInteractable);
                    nearbyInteractable = null;
                    StartCoroutine(FadeToBlack());
                }
            }
            else if (nearbyInteractable.CompareTag("Weapon"))
            {
                Destroy(nearbyInteractable);
                nearbyInteractable = null;
            }
        }
    }

    void FixedUpdate()
    {
        if (combatUI != null && combatUI.activeSelf) return;
        if (demoEndScreen != null && demoEndScreen.gameObject.activeSelf) return;
        
        rb.MovePosition(rb.position + movement.normalized * moveSpeed * Time.fixedDeltaTime);
    }

    IEnumerator FadeToBlack()
    {
        if (demoEndScreen != null)
        {
            demoEndScreen.gameObject.SetActive(true);
            while (demoEndScreen.alpha < 1f)
            {
                demoEndScreen.alpha += Time.deltaTime;
                yield return null;
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Key") || other.CompareTag("Weapon")) nearbyInteractable = other.gameObject;
        else if (other.CompareTag("Enemy") && combatUI != null) combatUI.SetActive(true);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Key") || other.CompareTag("Weapon")) nearbyInteractable = other.gameObject;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (nearbyInteractable == other.gameObject) nearbyInteractable = null;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("LockedDoor")) nearbyInteractable = collision.gameObject;
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("LockedDoor")) nearbyInteractable = collision.gameObject;
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (nearbyInteractable == collision.gameObject) nearbyInteractable = null;
    }
}