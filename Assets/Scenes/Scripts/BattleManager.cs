using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class BattleManager : MonoBehaviour
{
    public static BattleManager instance;

    public Transform enemyBoard;
    public Transform playerBoard;
    public GameObject slime;
    public GameObject combatUI;

    public bool isPlayerTurn = true;
    public bool hasWeapon = false;
    public int equippedWeapon = 0;
    public bool hasStickUnlocked = false;
    public bool hasSwordUnlocked = false;
    public bool hasKeyInInventory = false;

    public int currentEnemyCols = 3;
    public int currentEnemyRows = 2;

    private GameObject currentEnemy;
    private bool isBatFight = false;
    private int batAttackCounter = 0;

    private bool isLevelingUp = false;
    private int picksRemaining = 0;
    private bool[] unlockedBlocks;
    private RectTransform dynamicHudRect;

    private GameObject inventoryPanel;
    private Image[] slotImages = new Image[4];
    private Text[] slotTexts = new Text[4];

    private GameObject messageBox;
    private Text messageText;
    private Coroutine messageRoutine;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        EnsureEnemyBlocks(15);
        SetupPlayerBoard();
        CreateInventoryUI();
    }

    public void ShowMessage(string msg)
    {
        if (messageBox == null) return;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(msg));
    }

    IEnumerator MessageRoutine(string msg)
    {
        messageText.text = msg;
        messageBox.SetActive(true);
        yield return new WaitForSeconds(2.5f);
        messageBox.SetActive(false);
    }

    public void UnlockWeapon(int weaponId)
    {
        if (weaponId == 1) hasStickUnlocked = true;
        if (weaponId == 2) hasSwordUnlocked = true;
        EquipWeapon(weaponId);
    }

    public void EquipWeapon(int weaponId)
    {
        if (weaponId == 1 && !hasStickUnlocked) return;
        if (weaponId == 2 && !hasSwordUnlocked) return;

        equippedWeapon = weaponId;
        hasWeapon = (equippedWeapon > 0);
        RefreshInventoryUI();
    }

    public void ToggleInventory()
    {
        if (inventoryPanel == null) return;
        if (combatUI != null && combatUI.activeSelf) return;

        bool open = !inventoryPanel.activeSelf;
        inventoryPanel.SetActive(open);
        if (open) RefreshInventoryUI();
    }

    public bool IsInventoryOpen()
    {
        return inventoryPanel != null && inventoryPanel.activeSelf;
    }

    void CreateInventoryUI()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject invCanvasObj = new GameObject("InventoryCanvas");
        Canvas c = invCanvasObj.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 100;

        CanvasScaler cs = invCanvasObj.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        invCanvasObj.AddComponent<GraphicRaycaster>();

        inventoryPanel = new GameObject("InventoryPanel");
        inventoryPanel.transform.SetParent(invCanvasObj.transform, false);
        Image panelImg = inventoryPanel.AddComponent<Image>();
        panelImg.color = new Color(0.12f, 0.12f, 0.12f, 0.95f);
        RectTransform panelRt = inventoryPanel.GetComponent<RectTransform>();
        panelRt.sizeDelta = new Vector2(560, 420);

        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(inventoryPanel.transform, false);
        Text titleTxt = titleObj.AddComponent<Text>();
        titleTxt.font = font;
        titleTxt.text = "INVENTORY";
        titleTxt.fontSize = 28;
        titleTxt.alignment = TextAnchor.MiddleCenter;
        titleTxt.color = Color.white;
        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchoredPosition = new Vector2(0, 160);
        titleRt.sizeDelta = new Vector2(520, 50);

        for (int i = 0; i < 4; i++)
        {
            int slotIndex = i;
            GameObject slotObj = new GameObject("Slot_" + i);
            slotObj.transform.SetParent(inventoryPanel.transform, false);

            Image img = slotObj.AddComponent<Image>();
            slotImages[i] = img;

            Button btn = slotObj.AddComponent<Button>();
            if (i < 3)
            {
                btn.onClick.AddListener(() => EquipWeapon(slotIndex));
            }

            RectTransform rt = slotObj.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0, 80 - i * 70);
            rt.sizeDelta = new Vector2(480, 55);

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(slotObj.transform, false);
            Text txt = txtObj.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = 22;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            slotTexts[i] = txt;

            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.sizeDelta = new Vector2(460, 55);
        }

        inventoryPanel.SetActive(false);

        messageBox = new GameObject("MessageBox");
        messageBox.transform.SetParent(invCanvasObj.transform, false);
        Image msgImg = messageBox.AddComponent<Image>();
        msgImg.color = new Color(0.1f, 0.1f, 0.1f, 0.92f);
        RectTransform msgRt = messageBox.GetComponent<RectTransform>();
        msgRt.anchoredPosition = new Vector2(0, -380);
        msgRt.sizeDelta = new Vector2(900, 80);

        GameObject msgTxtObj = new GameObject("MessageText");
        msgTxtObj.transform.SetParent(messageBox.transform, false);
        messageText = msgTxtObj.AddComponent<Text>();
        messageText.font = font;
        messageText.fontSize = 26;
        messageText.alignment = TextAnchor.MiddleCenter;
        messageText.color = Color.white;
        RectTransform msgTxtRt = msgTxtObj.GetComponent<RectTransform>();
        msgTxtRt.sizeDelta = new Vector2(860, 75);

        messageBox.SetActive(false);
    }

    void RefreshInventoryUI()
    {
        if (inventoryPanel == null) return;

        bool[] activeSlots = { true, hasStickUnlocked, hasSwordUnlocked, hasKeyInInventory };

        slotTexts[0].text = "Bare Hands" + (equippedWeapon == 0 ? " [EQUIPPED]" : "");
        slotImages[0].color = (equippedWeapon == 0) ? new Color(0.2f, 0.55f, 0.2f) : new Color(0.28f, 0.28f, 0.28f);

        slotTexts[1].text = "Weak Stick" + (equippedWeapon == 1 ? " [EQUIPPED]" : "");
        slotImages[1].color = (equippedWeapon == 1) ? new Color(0.2f, 0.55f, 0.2f) : new Color(0.28f, 0.28f, 0.28f);

        slotTexts[2].text = "Sword" + (equippedWeapon == 2 ? " [EQUIPPED]" : "");
        slotImages[2].color = (equippedWeapon == 2) ? new Color(0.2f, 0.55f, 0.2f) : new Color(0.28f, 0.28f, 0.28f);

        slotTexts[3].text = "Golden Key";
        slotImages[3].color = new Color(0.6f, 0.5f, 0.1f);

        int visibleIndex = 0;
        for (int i = 0; i < 4; i++)
        {
            slotImages[i].gameObject.SetActive(activeSlots[i]);
            if (activeSlots[i])
            {
                RectTransform rt = slotImages[i].GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0, 80 - visibleIndex * 70);
                visibleIndex++;
            }
        }
    }

    void EnsureEnemyBlocks(int needed)
    {
        GameObject template = enemyBoard.GetChild(0).gameObject;
        while (enemyBoard.childCount < needed)
        {
            Instantiate(template, enemyBoard);
        }
    }

    public void StartBattle(GameObject enemy)
    {
        if (isLevelingUp) return;
        if (inventoryPanel != null) inventoryPanel.SetActive(false);

        currentEnemy = enemy;
        isBatFight = enemy.name.ToLower().Contains("bat");
        batAttackCounter = 0;
        isPlayerTurn = true;

        HealPlayerBoard();

        GridLayoutGroup grid = enemyBoard.GetComponent<GridLayoutGroup>();
        RectTransform rt = enemyBoard.GetComponent<RectTransform>();

        if (isBatFight)
        {
            currentEnemyCols = 5;
            currentEnemyRows = 3;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            rt.sizeDelta = new Vector2(330f, 210f);

            HashSet<int> batShape = new HashSet<int> { 0, 4, 5, 6, 7, 8, 9, 10, 12, 14 };
            for (int i = 0; i < enemyBoard.childCount; i++)
            {
                GameObject child = enemyBoard.GetChild(i).gameObject;
                Image img = child.GetComponent<Image>();
                if (i < 15)
                {
                    child.SetActive(true);
                    bool isBatBlock = batShape.Contains(i);
                    img.enabled = isBatBlock;
                    img.color = isBatBlock ? Color.red : Color.clear;
                }
                else
                {
                    child.SetActive(false);
                }
            }
        }
        else
        {
            currentEnemyCols = 3;
            currentEnemyRows = 2;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            rt.sizeDelta = new Vector2(210f, 150f);

            for (int i = 0; i < enemyBoard.childCount; i++)
            {
                GameObject child = enemyBoard.GetChild(i).gameObject;
                Image img = child.GetComponent<Image>();
                if (i < 6)
                {
                    child.SetActive(true);
                    img.enabled = true;
                    img.color = Color.red;
                }
                else
                {
                    child.SetActive(false);
                }
            }
        }

        UpdatePlayerHudSize();
        combatUI.SetActive(true);
    }

    void HealPlayerBoard()
    {
        if (unlockedBlocks == null) return;
        for (int i = 0; i < playerBoard.childCount; i++)
        {
            playerBoard.GetChild(i).GetComponent<Image>().color = unlockedBlocks[i] ? Color.red : Color.clear;
        }
    }

    void SetupPlayerBoard()
    {
        Image origImg = playerBoard.GetComponent<Image>();
        if (origImg != null && dynamicHudRect == null)
        {
            GameObject bgObj = new GameObject("DynamicPlayerHUD");
            bgObj.transform.SetParent(playerBoard.parent, false);
            bgObj.transform.SetSiblingIndex(playerBoard.GetSiblingIndex());

            Image bgImg = bgObj.AddComponent<Image>();
            bgImg.sprite = origImg.sprite;
            bgImg.color = origImg.color;
            bgImg.type = origImg.type;
            bgImg.pixelsPerUnitMultiplier = origImg.pixelsPerUnitMultiplier;

            dynamicHudRect = bgObj.GetComponent<RectTransform>();
            origImg.enabled = false;
        }

        int count = playerBoard.childCount;
        unlockedBlocks = new bool[count];

        int[] startingBlocks = { 7, 8, 9, 10, 13, 14, 15, 16 };
        foreach (int idx in startingBlocks)
        {
            if (idx < count) unlockedBlocks[idx] = true;
        }

        for (int i = 0; i < count; i++)
        {
            int index = i;
            GameObject blockObj = playerBoard.GetChild(i).gameObject;
            Image img = blockObj.GetComponent<Image>();
            Button btn = blockObj.GetComponent<Button>();

            if (btn != null)
            {
                btn.onClick.AddListener(() => OnPlayerBlockClicked(index));
            }

            EventTrigger trigger = blockObj.AddComponent<EventTrigger>();

            EventTrigger.Entry enterEntry = new EventTrigger.Entry();
            enterEntry.eventID = EventTriggerType.PointerEnter;
            enterEntry.callback.AddListener((data) => { OnPlayerBlockHoverEnter(index); });
            trigger.triggers.Add(enterEntry);

            EventTrigger.Entry exitEntry = new EventTrigger.Entry();
            exitEntry.eventID = EventTriggerType.PointerExit;
            exitEntry.callback.AddListener((data) => { OnPlayerBlockHoverExit(index); });
            trigger.triggers.Add(exitEntry);

            img.color = unlockedBlocks[i] ? Color.red : Color.clear;
        }

        UpdatePlayerHudSize();
    }

    bool CanUpgradeBlock(int index)
    {
        if (unlockedBlocks[index]) return false;

        int row = index / 6;
        int col = index % 6;

        if (row > 0 && unlockedBlocks[index - 6]) return true;
        if (row < 3 && unlockedBlocks[index + 6]) return true;
        if (col > 0 && unlockedBlocks[index - 1]) return true;
        if (col < 5 && unlockedBlocks[index + 1]) return true;

        return false;
    }

    void UpdatePlayerHudSize()
    {
        if (dynamicHudRect == null) return;

        int minCol = 6, maxCol = -1, minRow = 4, maxRow = -1;

        for (int i = 0; i < playerBoard.childCount; i++)
        {
            bool isVisible = unlockedBlocks[i] || (isLevelingUp && CanUpgradeBlock(i));
            if (isVisible)
            {
                int r = i / 6;
                int c = i % 6;
                if (c < minCol) minCol = c;
                if (c > maxCol) maxCol = c;
                if (r < minRow) minRow = r;
                if (r > maxRow) maxRow = r;
            }
        }

        if (maxCol < minCol) return;

        int visCols = maxCol - minCol + 1;
        int visRows = maxRow - minRow + 1;

        float width = visCols * 50f + (visCols - 1) * 10f + 40f;
        float height = visRows * 50f + (visRows - 1) * 10f + 40f;

        float offsetX = ((minCol + maxCol) / 2f - 2.5f) * 60f;
        float offsetY = (1.5f - (minRow + maxRow) / 2f) * 60f;

        RectTransform boardRect = playerBoard.GetComponent<RectTransform>();
        dynamicHudRect.anchorMin = boardRect.anchorMin;
        dynamicHudRect.anchorMax = boardRect.anchorMax;
        dynamicHudRect.pivot = boardRect.pivot;
        dynamicHudRect.anchoredPosition = boardRect.anchoredPosition + new Vector2(offsetX, offsetY);
        dynamicHudRect.sizeDelta = new Vector2(width, height);
    }

    void RefreshLevelUpSlots()
    {
        for (int i = 0; i < playerBoard.childCount; i++)
        {
            if (!unlockedBlocks[i])
            {
                playerBoard.GetChild(i).GetComponent<Image>().color = CanUpgradeBlock(i) ? new Color(1f, 1f, 1f, 0.3f) : Color.clear;
            }
        }
        UpdatePlayerHudSize();
    }

    void OnPlayerBlockHoverEnter(int index)
    {
        if (!isLevelingUp || !CanUpgradeBlock(index)) return;
        playerBoard.GetChild(index).GetComponent<Image>().color = Color.yellow;
    }

    void OnPlayerBlockHoverExit(int index)
    {
        if (!isLevelingUp || !CanUpgradeBlock(index)) return;
        playerBoard.GetChild(index).GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.3f);
    }

    public void PlayerAttacked()
    {
        if (!isPlayerTurn || isLevelingUp) return;
        isPlayerTurn = false;
        
        StartCoroutine(CheckBattleState());
    }

    IEnumerator CheckBattleState()
    {
        yield return new WaitForSeconds(0.5f);

        bool enemyDead = true;
        foreach (Transform child in enemyBoard)
        {
            if (!child.gameObject.activeSelf) continue;
            Image img = child.GetComponent<Image>();
            if (img.enabled && img.color != Color.black)
            {
                enemyDead = false;
                break;
            }
        }

        //
        if (enemyDead)
        {
            GameObject defeatedEnemy = currentEnemy != null ? currentEnemy : slime;

            if (defeatedEnemy != null)
            {
                Collider2D enemyCollider = defeatedEnemy.GetComponent<Collider2D>();
                if (enemyCollider != null)
                    enemyCollider.enabled = false;
                Animator enemyAnimator = defeatedEnemy.GetComponentInChildren<Animator>();

                if (enemyAnimator != null)
                    enemyAnimator.SetTrigger("Die");
            }

            yield return new WaitForSeconds(1.5f);

            if (defeatedEnemy != null)
                Destroy(defeatedEnemy);
            StartLevelUp();
        }
        //
        else
        {
            EnemyAttack();

            if (IsPlayerDead())
            {
                yield return new WaitForSeconds(1.5f);
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            else
            {
                isPlayerTurn = true;
            }
        }
    }

    bool IsPlayerDead()
    {
        for (int i = 0; i < playerBoard.childCount; i++)
        {
            if (unlockedBlocks[i] && playerBoard.GetChild(i).GetComponent<Image>().color == Color.red)
            {
                return false;
            }
        }
        return true;
    }

    void StartLevelUp()
    {
        HealPlayerBoard();
        isLevelingUp = true;
        picksRemaining = 2;
        RefreshLevelUpSlots();
    }


    void OnPlayerBlockClicked(int index)
    {
        if (!isLevelingUp || !CanUpgradeBlock(index)) return;

        unlockedBlocks[index] = true;
        playerBoard.GetChild(index).GetComponent<Image>().color = Color.red;
        picksRemaining--;

        if (picksRemaining > 0)
        {
            RefreshLevelUpSlots();
        }
        else
        {
            isLevelingUp = false;

            for (int i = 0; i < playerBoard.childCount; i++)
            {
                if (!unlockedBlocks[i])
                {
                    playerBoard.GetChild(i).GetComponent<Image>().color = Color.clear;
                }
            }

            UpdatePlayerHudSize();
            combatUI.SetActive(false);
            isPlayerTurn = true;

            PlayerMovement player = FindObjectOfType<PlayerMovement>();

            if (player != null)
            {
                player.EndCombat();
            }
        }
    }

    void EnemyAttack()
    {
        int maxAttempts = 50;
        while (maxAttempts > 0)
        {
            int randomBlock = Random.Range(0, playerBoard.childCount);
            Image img = playerBoard.GetChild(randomBlock).GetComponent<Image>();
            
            if (unlockedBlocks[randomBlock] && img.color == Color.red)
            {
                img.color = Color.black;
                break;
            }
            maxAttempts--;
        }

        if (isBatFight)
        {
            batAttackCounter++;
            if (batAttackCounter % 2 == 1)
            {
                LifestealBatBlock();
            }
        }
    }

    void LifestealBatBlock()
    {
        List<Image> damagedBlocks = new List<Image>();
        foreach (Transform child in enemyBoard)
        {
            if (child.gameObject.activeSelf)
            {
                Image img = child.GetComponent<Image>();
                if (img.enabled && img.color == Color.black) damagedBlocks.Add(img);
            }
        }

        if (damagedBlocks.Count > 0)
        {
            int rand = Random.Range(0, damagedBlocks.Count);
            damagedBlocks[rand].color = Color.red;
        }
    }
}