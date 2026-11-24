using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class DamageBlockScript : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public static bool isHorizontal = false; 
    private bool isHovering = false;
    private Color defaultColor = Color.red;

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
        Image img = GetComponent<Image>();
        if (!img.enabled || img.color == Color.black) return;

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
        Image img = GetComponent<Image>();
        if (!BattleManager.instance.isPlayerTurn || !img.enabled || img.color == Color.black) return;

        List<int> targets = GetTargetIndices();
        foreach (int idx in targets)
        {
            TurnBlack(idx);
        }

        isHovering = false;
        ClearHover();
        BattleManager.instance.PlayerAttacked();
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
                    if (rows > 1) results.Add(myIndex + cols);
                    if (rows > 2) results.Add(myIndex + cols * 2);
                }
                else if (r == rows - 1)
                {
                    if (rows > 1) results.Add(myIndex - cols);
                    if (rows > 2) results.Add(myIndex - cols * 2);
                }
                else
                {
                    results.Add(myIndex - cols);
                    results.Add(myIndex + cols);
                }
            }
            else
            {
                if (c == 0)
                {
                    if (cols > 1) results.Add(myIndex + 1);
                    if (cols > 2) results.Add(myIndex + 2);
                }
                else if (c == cols - 1)
                {
                    if (cols > 1) results.Add(myIndex - 1);
                    if (cols > 2) results.Add(myIndex - 2);
                }
                else
                {
                    results.Add(myIndex - 1);
                    results.Add(myIndex + 1);
                }
            }
        }
        else if (weapon == 2)
        {
            if (!isHorizontal)
            {
                if (r > 0) results.Add(myIndex - cols);
                if (r < rows - 1) results.Add(myIndex + cols);
                if (c > 0) results.Add(myIndex - 1);
                if (c < cols - 1) results.Add(myIndex + 1);
            }
            else
            {
                if (r > 0 && c > 0) results.Add(myIndex - cols - 1);
                if (r > 0 && c < cols - 1) results.Add(myIndex - cols + 1);
                if (r < rows - 1 && c > 0) results.Add(myIndex + cols - 1);
                if (r < rows - 1 && c < cols - 1) results.Add(myIndex + cols + 1);
            }
        }

        return results;
    }

    void Highlight(int index, Color c)
    {
        if (index < 0 || index >= transform.parent.childCount) return;
        Image img = transform.parent.GetChild(index).GetComponent<Image>();
        if (img.enabled && img.color != Color.black) img.color = c;
    }

    void ResetColor(int index)
    {
        if (index < 0 || index >= transform.parent.childCount) return;
        Image img = transform.parent.GetChild(index).GetComponent<Image>();
        if (img.enabled && img.color != Color.black) img.color = defaultColor;
    }

    void TurnBlack(int index)
    {
        if (index < 0 || index >= transform.parent.childCount) return;
        Image img = transform.parent.GetChild(index).GetComponent<Image>();
        if (img.enabled) img.color = Color.black;
    }
}