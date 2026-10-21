using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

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
        if (isHovering && Input.GetMouseButtonDown(1) && BattleManager.instance.isPlayerTurn)
        {
            ClearHover();
            isHorizontal = !isHorizontal;
            ShowHover();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!BattleManager.instance.isPlayerTurn) return;
        isHovering = true;
        ShowHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        ClearHover();
    }

    void ShowHover()
    {
        int target = GetTargetIndex();
        Highlight(transform.GetSiblingIndex(), Color.yellow);
        if (target != -1) Highlight(target, Color.yellow);
    }

    void ClearHover()
    {
        int target = GetTargetIndex();
        ResetColor(transform.GetSiblingIndex());
        if (target != -1) ResetColor(target);
    }

    void TakeDamagePattern()
    {
        if (!BattleManager.instance.isPlayerTurn || GetComponent<Image>().color == Color.black) return;

        int target = GetTargetIndex();
        TurnBlack(transform.GetSiblingIndex());
        if (target != -1) TurnBlack(target);

        ClearHover();
        BattleManager.instance.PlayerAttacked();
    }

    int GetTargetIndex()
    {
        int myIndex = transform.GetSiblingIndex();

        if (!isHorizontal)
        {
            if (myIndex < 3) return myIndex + 3;
            else return myIndex - 3;
        }
        else
        {
            if (myIndex == 2 || myIndex == 5) return myIndex - 1;
            else return myIndex + 1;
        }
    }

    void Highlight(int index, Color c)
    {
        Image img = transform.parent.GetChild(index).GetComponent<Image>();
        if (img.color != Color.black) img.color = c;
    }

    void ResetColor(int index)
    {
        Image img = transform.parent.GetChild(index).GetComponent<Image>();
        if (img.color != Color.black) img.color = defaultColor;
    }

    void TurnBlack(int index)
    {
        transform.parent.GetChild(index).GetComponent<Image>().color = Color.black;
    }
}