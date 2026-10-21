using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class BattleManager : MonoBehaviour
{
    public static BattleManager instance;

    public Transform enemyBoard;
    public Transform playerBoard;
    public GameObject slime;
    public GameObject combatUI;

    public bool isPlayerTurn = true;

    void Awake()
    {
        instance = this;
    }

    public void PlayerAttacked()
    {
        if (!isPlayerTurn) return;
        isPlayerTurn = false;
        
        StartCoroutine(CheckBattleState());
    }

    IEnumerator CheckBattleState()
    {
        yield return new WaitForSeconds(0.5f);

        bool slimeDead = true;
        foreach (Transform child in enemyBoard)
        {
            if (child.GetComponent<Image>().color != Color.black)
            {
                slimeDead = false;
                break;
            }
        }

        if (slimeDead)
        {
            if (slime != null) slime.GetComponent<Collider2D>().enabled = false;
            
            combatUI.SetActive(false);
            yield return new WaitForSeconds(2f);
            if (slime != null) Destroy(slime);
        }
        else
        {
            SlimeAttack();
            isPlayerTurn = true;
        }
    }

    void SlimeAttack()
    {
        int maxAttempts = 20;
        while (maxAttempts > 0)
        {
            int randomBlock = Random.Range(0, playerBoard.childCount);
            Image img = playerBoard.GetChild(randomBlock).GetComponent<Image>();
            
            if (img.color != Color.black)
            {
                img.color = Color.black;
                break;
            }
            maxAttempts--;
        }
    }
}