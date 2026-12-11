using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class DamageBlockScript : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public static bool isHorizontal = false; 
    private bool isHovering = false;

    void Start()
    {
        GetComponent<Button>().onClick.AddListener(TakeDamagePattern);
    }

    void Update()
    {
        if (isHovering && Input.GetMouseButtonDown(1) && BattleManager.instance.isPlayerTurn && BattleManager.instance.equippedWeapon > 0)
        {
            ClearHover();
            isHorizontal = !isHorizontal;
            ShowHover();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!BattleManager.instance.isPlayerTurn) return;
        int myIndex = transform.GetSiblingIndex();
        Image img = GetComponent<Image>();
        if (!img.enabled || BattleManager.instance.GetEnemyBlockHP(myIndex) <= 0) return;

        isHovering = true;
        ShowHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isHovering) return;
        isHovering = false;
        ClearHover();
    }

    void ShowHover()
    {
        List<int> targets = GetTargetIndices();
        foreach (int idx in targets)
        {
            Highlight(idx, Color.yellow);
        }
    }

    void ClearHover()
    {
        List<int> targets = GetTargetIndices();
        foreach (int idx in targets)
        {
            ResetColor(idx);
        }
    }

    void TakeDamagePattern()
    {
        int myIndex = transform.GetSiblingIndex();
        Image img = GetComponent<Image>();
        if (!BattleManager.instance.isPlayerTurn || !img.enabled || BattleManager.instance.GetEnemyBlockHP(myIndex) <= 0) return;

        List<int> targets = GetTargetIndices();
        isHovering = false;
        ClearHover();

        foreach (int idx in targets)
        {
            BattleManager.instance.DamageEnemyBlock(idx);
        }

        BattleManager.instance.PlayerAttacked();
    }

    bool IsBlockAlive(int index)
    {
        if (index < 0 || index >= transform.parent.childCount) return false;
        Transform child = transform.parent.GetChild(index);
        if (!child.gameObject.activeSelf) return false;
        Image img = child.GetComponent<Image>();
        return img.enabled && BattleManager.instance.GetEnemyBlockHP(index) > 0;
    }

    List<int> GetTargetIndices()
    {
        int myIndex = transform.GetSiblingIndex();
        List<int> results = new List<int> { myIndex };

        int weapon = BattleManager.instance.equippedWeapon;
        if (weapon == 0) return results;

        int cols = BattleManager.instance.currentEnemyCols;
        int rows = BattleManager.instance.currentEnemyRows;

        int r = myIndex / cols;
        int c = myIndex % cols;

        if (weapon == 1)
        {
            if (!isHorizontal)
            {
                if (r == 0)
                {
                    int step1 = myIndex + cols;
                    int step2 = myIndex + cols * 2;
                    if (rows > 1 && IsBlockAlive(step1))
                    {
                        results.Add(step1);
                        if (rows > 2 && IsBlockAlive(step2)) results.Add(step2);
                    }
                }
                else if (r == rows - 1)
                {
                    int step1 = myIndex - cols;
                    int step2 = myIndex - cols * 2;
                    if (rows > 1 && IsBlockAlive(step1))
                    {
                        results.Add(step1);
                        if (rows > 2 && IsBlockAlive(step2)) results.Add(step2);
                    }
                }
                else
                {
                    int up = myIndex - cols;
                    int down = myIndex + cols;
                    if (IsBlockAlive(up)) results.Add(up);
                    if (IsBlockAlive(down)) results.Add(down);
                }
            }
            else
            {
                if (c == 0)
                {
                    int step1 = myIndex + 1;
                    int step2 = myIndex + 2;
                    if (cols > 1 && IsBlockAlive(step1))
                    {
                        results.Add(step1);
                        if (cols > 2 && IsBlockAlive(step2)) results.Add(step2);
                    }
                }
                else if (c == cols - 1)
                {
                    int step1 = myIndex - 1;
                    int step2 = myIndex - 2;
                    if (cols > 1 && IsBlockAlive(step1))
                    {
                        results.Add(step1);
                        if (cols > 2 && IsBlockAlive(step2)) results.Add(step2);
                    }
                }
                else
                {
                    int left = myIndex - 1;
                    int right = myIndex + 1;
                    if (IsBlockAlive(left)) results.Add(left);
                    if (IsBlockAlive(right)) results.Add(right);
                }
            }
        }
        else if (weapon == 2)
        {
            if (!isHorizontal)
            {
                if (r > 0 && IsBlockAlive(myIndex - cols)) results.Add(myIndex - cols);
                if (r < rows - 1 && IsBlockAlive(myIndex + cols)) results.Add(myIndex + cols);
                if (c > 0 && IsBlockAlive(myIndex - 1)) results.Add(myIndex - 1);
                if (c < cols - 1 && IsBlockAlive(myIndex + 1)) results.Add(myIndex + 1);
            }
            else
            {
                if (r > 0 && c > 0 && IsBlockAlive(myIndex - cols - 1)) results.Add(myIndex - cols - 1);
                if (r > 0 && c < cols - 1 && IsBlockAlive(myIndex - cols + 1)) results.Add(myIndex - cols + 1);
                if (r < rows - 1 && c > 0 && IsBlockAlive(myIndex + cols - 1)) results.Add(myIndex + cols - 1);
                if (r < rows - 1 && c < cols - 1 && IsBlockAlive(myIndex + cols + 1)) results.Add(myIndex + cols + 1);
            }
        }

        return results;
    }

    void Highlight(int index, Color c)
    {
        if (index < 0 || index >= transform.parent.childCount) return;
        Image img = transform.parent.GetChild(index).GetComponent<Image>();
        if (img.enabled && BattleManager.instance.GetEnemyBlockHP(index) > 0) img.color = c;
    }

    void ResetColor(int index)
    {
        BattleManager.instance.RefreshEnemyBlockColor(index);
    }
}