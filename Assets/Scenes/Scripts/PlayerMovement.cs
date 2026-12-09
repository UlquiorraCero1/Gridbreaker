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
        if (BattleManager.instance != null && (Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.Tab)))
        {
            BattleManager.instance.ToggleInventory();
        }

        if (combatUI != null && combatUI.activeSelf) return;
        if (BattleManager.instance != null && BattleManager.instance.IsInventoryOpen()) return;
        if (demoEndScreen != null && demoEndScreen.gameObject.activeSelf) return;

        movement.x = Input.GetAxisRaw("Horizontal");
        movement.y = Input.GetAxisRaw("Vertical");

        if (Input.GetKeyDown(KeyCode.Space) && nearbyInteractable != null)
        {
            if (nearbyInteractable.CompareTag("Key"))
            {
                hasKey = true;
                if (BattleManager.instance != null)
                {
                    BattleManager.instance.hasKeyInInventory = true;
                    BattleManager.instance.ShowMessage("Key Found!");
                }
                Destroy(nearbyInteractable);
                nearbyInteractable = null;
            }
            else if (nearbyInteractable.CompareTag("LockedDoor"))
            {
                if (hasKey)
                {
                    if (BattleManager.instance != null) BattleManager.instance.hasKeyInInventory = false;
                    Destroy(nearbyInteractable);
                    nearbyInteractable = null;
                }
                else
                {
                    if (BattleManager.instance != null)
                    {
                        BattleManager.instance.ShowMessage("Locked! Maybe there's a key laying around here somewhere...");
                    }
                }
            }
            else if (nearbyInteractable.CompareTag("Weapon"))
            {
                if (BattleManager.instance != null)
                {
                    string itemName = nearbyInteractable.name.ToLower();
                    if (itemName.Contains("bossbandage"))
                    {
                        BattleManager.instance.AddBandages(5);
                        BattleManager.instance.ShowMessage("5 Bandages Acquired!");
                    }
                    else if (itemName.Contains("bandage"))
                    {
                        BattleManager.instance.AddBandages(3);
                        BattleManager.instance.ShowMessage("3 Bandages Acquired!");
                    }
                    else if (itemName.Contains("sword"))
                    {
                        BattleManager.instance.UnlockWeapon(2);
                        BattleManager.instance.ShowMessage("Sword Acquired!");
                    }
                    else
                    {
                        BattleManager.instance.UnlockWeapon(1);
                        BattleManager.instance.ShowMessage("Weak Stick Acquired!");
                    }
                }
                Destroy(nearbyInteractable);
                nearbyInteractable = null;
            }
        }
    }

    void FixedUpdate()
    {
        if (combatUI != null && combatUI.activeSelf) return;
        if (BattleManager.instance != null && BattleManager.instance.IsInventoryOpen()) return;
        if (demoEndScreen != null && demoEndScreen.gameObject.activeSelf) return;
        
        rb.MovePosition(rb.position + movement.normalized * moveSpeed * Time.fixedDeltaTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Key") || other.CompareTag("Weapon")) nearbyInteractable = other.gameObject;
        else if (other.CompareTag("Enemy") && BattleManager.instance != null)
        {
            BattleManager.instance.StartBattle(other.gameObject);
        }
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