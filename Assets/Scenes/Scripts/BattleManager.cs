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
    public bool ghostFightUnlocked = false;

    public int currentEnemyCols = 3;
    public int currentEnemyRows = 2;

    private GameObject currentEnemy;
    private bool isBatFight = false;
    private bool isBossFight = false;
    private bool isGhostFight = false;
    private int batAttackCounter = 0;
    private int[] enemyBlockHP = new int[25];
    private Color armorColor = new Color(1f, 0.55f, 0f);
    private Color playerDefaultColor = Color.white;
    private Color enemyDefaultColor = Color.white;

    private bool isLevelingUp = false;
    private int picksRemaining = 0;
    private bool[] unlockedBlocks;
    private bool[] playerBlockDamaged;
    private int healsRemaining = 0;
    private bool hasLootedBandages = false;
    private RectTransform dynamicHudRect;
    private Text bandageText;

    private GameObject inventoryPanel;
    private Image[] slotImages = new Image[5];
    private Text[] slotTexts = new Text[5];

    private GameObject messageBox;
    private Text messageText;
    private Coroutine messageRoutine;

    void Awake()
    {
        instance = this;
        if (playerBoard != null && playerBoard.childCount > 0)
            playerDefaultColor = playerBoard.GetChild(0).GetComponent<Image>().color;
        if (enemyBoard != null && enemyBoard.childCount > 0)
            enemyDefaultColor = enemyBoard.GetChild(0).GetComponent<Image>().color;
    }

    void Start()
    {
        EnsureEnemyBlocks(25);
        SetupPlayerBoard();
        CreateInventoryUI();
    }

    void UnfreezePlayer()
    {
        PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
        if (pm != null) pm.EndCombat();
    }

    public void AddBandages(int amount)
    {
        healsRemaining += amount;
        hasLootedBandages = true;
        UpdateBandageUI();
        RefreshInventoryUI();
    }

    void SpawnBandagePickup(GameObject enemyObj)
    {
        if (enemyObj == null) return;
        SpriteRenderer enemySr = enemyObj.GetComponentInChildren<SpriteRenderer>();

        string dropName = isBossFight ? "BossBandageDrop" : "BandageDrop";
        GameObject drop = new GameObject(dropName);
        drop.transform.SetParent(enemyObj.transform.parent, true);
        drop.transform.position = enemyObj.transform.position;
        drop.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
        drop.tag = "Weapon";

        SpriteRenderer sr = drop.AddComponent<SpriteRenderer>();
        if (enemySr != null)
        {
            sr.sprite = enemySr.sprite;
            sr.sortingLayerID = enemySr.sortingLayerID;
            sr.sortingOrder = 1;
        }
        sr.color = new Color(0.2f, 0.95f, 0.3f);

        CircleCollider2D col = drop.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 1.2f;
    }

    public bool IsInCombat()
    {
        return combatUI != null && combatUI.activeSelf;
    }

    public int GetEnemyBlockHP(int index)
    {
        if (index < 0 || index >= enemyBlockHP.Length) return 0;
        return enemyBlockHP[index];
    }

    public void DamageEnemyBlock(int index)
    {
        if (index < 0 || index >= enemyBoard.childCount) return;
        Image img = enemyBoard.GetChild(index).GetComponent<Image>();
        if (!img.enabled || enemyBlockHP[index] <= 0) return;

        enemyBlockHP[index]--;
        RefreshEnemyBlockColor(index);
    }

    public void RefreshEnemyBlockColor(int index)
    {
        if (index < 0 || index >= enemyBoard.childCount) return;
        Image img = enemyBoard.GetChild(index).GetComponent<Image>();
        if (!img.enabled)
        {
            img.color = Color.clear;
            return;
        }

        if (enemyBlockHP[index] >= 2) img.color = armorColor;
        else if (enemyBlockHP[index] == 1) img.color = enemyDefaultColor;
        else img.color = Color.black;
    }

    void RefreshPlayerBlockColor(int index)
    {
        if (index < 0 || index >= playerBoard.childCount) return;
        Image img = playerBoard.GetChild(index).GetComponent<Image>();
        if (!unlockedBlocks[index])
        {
            img.color = (isLevelingUp && CanUpgradeBlock(index)) ? new Color(1f, 1f, 1f, 0.3f) : Color.clear;
        }
        else
        {
            img.color = playerBlockDamaged[index] ? Color.black : playerDefaultColor;
        }
    }

    void UpdateBandageUI()
    {
        if (bandageText == null) return;
        if (isLevelingUp)
        {
            bandageText.text = "LEVEL UP! Pick " + picksRemaining + " new HP";
            bandageText.color = Color.yellow;
        }
        else if (hasLootedBandages || healsRemaining > 0)
        {
            bandageText.text = "Bandages (2x2 Heal): " + healsRemaining;
            bandageText.color = healsRemaining > 0 ? Color.green : Color.gray;
        }
        else
        {
            bandageText.text = "";
        }
    }

    List<int> GetHealPatternIndices(int index)
    {
        int row = index / 6;
        int col = index % 6;

        int[] drs = { 0, 0, -1, -1 };
        int[] dcs = { 0, -1, 0, -1 };

        List<int> bestPattern = new List<int> { index };
        int bestDamagedScore = -1;
        int bestUnlockedScore = -1;

        for (int k = 0; k < 4; k++)
        {
            int r0 = row + drs[k];
            int c0 = col + dcs[k];

            if (r0 < 0 || r0 > 2 || c0 < 0 || c0 > 4) continue;

            List<int> candidate = new List<int>
            {
                r0 * 6 + c0,
                r0 * 6 + (c0 + 1),
                (r0 + 1) * 6 + c0,
                (r0 + 1) * 6 + (c0 + 1)
            };

            int damagedCount = 0;
            int unlockedCount = 0;
            foreach (int b in candidate)
            {
                if (unlockedBlocks[b])
                {
                    unlockedCount++;
                    if (playerBlockDamaged[b]) damagedCount++;
                }
            }

            if (damagedCount > bestDamagedScore || (damagedCount == bestDamagedScore && unlockedCount > bestUnlockedScore))
            {
                bestDamagedScore = damagedCount;
                bestUnlockedScore = unlockedCount;
                bestPattern = candidate;
            }
        }

        return bestPattern;
    }

    public void ShowMessage(string msg, float duration = 2.5f)
    {
        if (messageBox == null) return;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(msg, duration));
    }

    IEnumerator MessageRoutine(string msg, float duration)
    {
        messageText.text = msg;
        messageBox.SetActive(true);
        yield return new WaitForSeconds(duration);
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
        panelRt.sizeDelta = new Vector2(560, 460);

        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(inventoryPanel.transform, false);
        Text titleTxt = titleObj.AddComponent<Text>();
        titleTxt.font = font;
        titleTxt.text = "INVENTORY";
        titleTxt.fontSize = 28;
        titleTxt.alignment = TextAnchor.MiddleCenter;
        titleTxt.color = Color.white;
        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchoredPosition = new Vector2(0, 180);
        titleRt.sizeDelta = new Vector2(520, 50);

        for (int i = 0; i < 5; i++)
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
            rt.anchoredPosition = new Vector2(0, 100 - i * 68);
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
        msgRt.sizeDelta = new Vector2(950, 80);

        GameObject msgTxtObj = new GameObject("MessageText");
        msgTxtObj.transform.SetParent(messageBox.transform, false);
        messageText = msgTxtObj.AddComponent<Text>();
        messageText.font = font;
        messageText.fontSize = 26;
        messageText.alignment = TextAnchor.MiddleCenter;
        messageText.color = Color.white;
        RectTransform msgTxtRt = msgTxtObj.GetComponent<RectTransform>();
        msgTxtRt.sizeDelta = new Vector2(910, 75);

        messageBox.SetActive(false);
    }

    void RefreshInventoryUI()
    {
        if (inventoryPanel == null) return;

        bool[] activeSlots = { true, hasStickUnlocked, hasSwordUnlocked, hasLootedBandages && healsRemaining > 0, hasKeyInInventory };

        slotTexts[0].text = "Bare Hands" + (equippedWeapon == 0 ? " [EQUIPPED]" : "");
        slotImages[0].color = (equippedWeapon == 0) ? new Color(0.2f, 0.55f, 0.2f) : new Color(0.28f, 0.28f, 0.28f);

        slotTexts[1].text = "Weak Stick" + (equippedWeapon == 1 ? " [EQUIPPED]" : "");
        slotImages[1].color = (equippedWeapon == 1) ? new Color(0.2f, 0.55f, 0.2f) : new Color(0.28f, 0.28f, 0.28f);

        slotTexts[2].text = "Sword" + (equippedWeapon == 2 ? " [EQUIPPED]" : "");
        slotImages[2].color = (equippedWeapon == 2) ? new Color(0.2f, 0.55f, 0.2f) : new Color(0.28f, 0.28f, 0.28f);

        slotTexts[3].text = "Bandages: x" + healsRemaining;
        slotImages[3].color = new Color(0.15f, 0.45f, 0.35f);

        slotTexts[4].text = "Golden Key";
        slotImages[4].color = new Color(0.6f, 0.5f, 0.1f);

        int visibleIndex = 0;
        for (int i = 0; i < 5; i++)
        {
            slotImages[i].gameObject.SetActive(activeSlots[i]);
            if (activeSlots[i])
            {
                RectTransform rt = slotImages[i].GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0, 100 - visibleIndex * 68);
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
        SaveCheckpoint(enemy);

        string eName = enemy.name.ToLower();
        isBatFight = eName.Contains("bat");
        isBossFight = eName.Contains("boss");
        isGhostFight = eName.Contains("ghost");
        batAttackCounter = 0;
        isPlayerTurn = true;

        HealPlayerBoard();
        UpdateBandageUI();

        GridLayoutGroup grid = enemyBoard.GetComponent<GridLayoutGroup>();
        RectTransform rt = enemyBoard.GetComponent<RectTransform>();

        if (isBossFight || isGhostFight)
        {
            currentEnemyCols = 5;
            currentEnemyRows = 5;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            rt.sizeDelta = new Vector2(330f, 330f);

            HashSet<int> bossArmored = new HashSet<int> { 7, 11, 12, 13, 17 };
            HashSet<int> ghostArmored = new HashSet<int> { 1, 2, 3, 7, 11, 12, 13, 17 };
            HashSet<int> bossCutouts = new HashSet<int> { 0, 4, 20, 24 };
            HashSet<int> ghostCutouts = new HashSet<int> { 0, 4, 6, 8, 21, 23 };

            for (int i = 0; i < enemyBoard.childCount; i++)
            {
                GameObject child = enemyBoard.GetChild(i).gameObject;
                Image img = child.GetComponent<Image>();
                if (i < 25)
                {
                    child.SetActive(true);
                    bool activeBlock = isGhostFight ? !ghostCutouts.Contains(i) : !bossCutouts.Contains(i);
                    img.enabled = activeBlock;
                    if (!activeBlock) enemyBlockHP[i] = 0;
                    else
                    {
                        bool isArmored = isGhostFight ? ghostArmored.Contains(i) : bossArmored.Contains(i);
                        enemyBlockHP[i] = isArmored ? 2 : 1;
                    }
                    RefreshEnemyBlockColor(i);
                }
                else
                {
                    child.SetActive(false);
                }
            }
        }
        else if (isBatFight)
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
                    enemyBlockHP[i] = isBatBlock ? 1 : 0;
                    RefreshEnemyBlockColor(i);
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
                    enemyBlockHP[i] = 1;
                    RefreshEnemyBlockColor(i);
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
            playerBlockDamaged[i] = false;
            RefreshPlayerBlockColor(i);
        }
    }

    void SetupPlayerBoard()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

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

            GameObject lblObj = new GameObject("BandageLabel");
            lblObj.transform.SetParent(dynamicHudRect, false);
            bandageText = lblObj.AddComponent<Text>();
            bandageText.font = font;
            bandageText.fontSize = 20;
            bandageText.alignment = TextAnchor.MiddleCenter;
            bandageText.color = Color.green;
            RectTransform lblRt = lblObj.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0.5f, 1f);
            lblRt.anchorMax = new Vector2(0.5f, 1f);
            lblRt.pivot = new Vector2(0.5f, 0f);
            lblRt.anchoredPosition = new Vector2(0, 6f);
            lblRt.sizeDelta = new Vector2(360f, 30f);
        }

        int count = playerBoard.childCount;
        unlockedBlocks = new bool[count];
        playerBlockDamaged = new bool[count];

        int[] startingBlocks = { 7, 8, 9, 10, 13, 14, 15, 16 };
        foreach (int idx in startingBlocks)
        {
            if (idx < count) unlockedBlocks[idx] = true;
        }

        for (int i = 0; i < count; i++)
        {
            int index = i;
            GameObject blockObj = playerBoard.GetChild(i).gameObject;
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

            RefreshPlayerBlockColor(i);
        }

        UpdatePlayerHudSize();
        UpdateBandageUI();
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
            RefreshPlayerBlockColor(i);
        }
        UpdatePlayerHudSize();
        UpdateBandageUI();
    }

    void OnPlayerBlockHoverEnter(int index)
    {
        if (isLevelingUp)
        {
            if (!CanUpgradeBlock(index)) return;
            playerBoard.GetChild(index).GetComponent<Image>().color = Color.yellow;
        }
        else if (isPlayerTurn && healsRemaining > 0 && unlockedBlocks[index] && playerBlockDamaged[index])
        {
            List<int> pattern = GetHealPatternIndices(index);
            foreach (int b in pattern)
            {
                if (unlockedBlocks[b] && playerBlockDamaged[b])
                {
                    playerBoard.GetChild(b).GetComponent<Image>().color = Color.green;
                }
            }
        }
    }

    void OnPlayerBlockHoverExit(int index)
    {
        if (isLevelingUp)
        {
            if (!CanUpgradeBlock(index)) return;
            RefreshPlayerBlockColor(index);
        }
        else
        {
            for (int i = 0; i < playerBoard.childCount; i++)
            {
                RefreshPlayerBlockColor(i);
            }
        }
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
        for (int i = 0; i < enemyBoard.childCount; i++)
        {
            Transform child = enemyBoard.GetChild(i);
            if (!child.gameObject.activeSelf) continue;
            Image img = child.GetComponent<Image>();
            if (img.enabled && enemyBlockHP[i] > 0)
            {
                enemyDead = false;
                break;
            }
        }

        if (enemyDead)
        {
            GameObject defeatedEnemy = currentEnemy != null ? currentEnemy : slime;
            if (defeatedEnemy != null)
            {
                Collider2D enemyCollider = defeatedEnemy.GetComponent<Collider2D>();
                if (enemyCollider != null) enemyCollider.enabled = false;

                Animator enemyAnimator = defeatedEnemy.GetComponentInChildren<Animator>();
                if (enemyAnimator != null)
                {
                    foreach (AnimatorControllerParameter param in enemyAnimator.parameters)
                    {
                        if (param.type == AnimatorControllerParameterType.Trigger)
                            enemyAnimator.SetTrigger(param.name);
                        else if (param.type == AnimatorControllerParameterType.Bool)
                            enemyAnimator.SetBool(param.name, true);
                    }
                }
            }

            if (isBatFight || isBossFight)
            {
                SpawnBandagePickup(defeatedEnemy);
            }

            if (isBossFight)
            {
                ghostFightUnlocked = true;
                ShowMessage("You hear the terrifying howling of a Ghost echoing from Room 2...", 4f);
            }
            else if (isGhostFight)
            {
                ShowMessage("SECRET BOSS DEFEATED! YOU CONQUERED GRIDBREAKER!", 5f);
            }

            yield return new WaitForSeconds(1.5f);
            if (defeatedEnemy != null) Destroy(defeatedEnemy);
            StartLevelUp();
        }
        else
        {
            EnemyAttack();

            if (IsPlayerDead())
            {
                yield return new WaitForSeconds(1.5f);
                LoadCheckpoint();
            }
            else
            {
                isPlayerTurn = true;
            }
        }
    }

    void SaveCheckpoint(GameObject enemy)
    {
        PlayerPrefs.SetInt("SavedBandages", healsRemaining);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && enemy != null)
        {
            Vector3 pushBack = (player.transform.position - enemy.transform.position).normalized * 0.8f;
            Vector3 safePos = player.transform.position + pushBack;
            PlayerPrefs.SetFloat("SavePosX", safePos.x);
            PlayerPrefs.SetFloat("SavePosY", safePos.y);
        }

        PlayerPrefs.Save();
    }

    void LoadCheckpoint()
    {
        healsRemaining = PlayerPrefs.GetInt("SavedBandages", healsRemaining);
        HealPlayerBoard();
        UpdateBandageUI();
        RefreshInventoryUI();

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && PlayerPrefs.HasKey("SavePosX"))
        {
            float x = PlayerPrefs.GetFloat("SavePosX");
            float y = PlayerPrefs.GetFloat("SavePosY");
            player.transform.position = new Vector3(x, y, 0f);
        }

        combatUI.SetActive(false);
        isPlayerTurn = true;
        UnfreezePlayer();
        ShowMessage("Checkpoint Loaded! Health & Bandages Restored.", 3f);
    }

    bool IsPlayerDead()
    {
        for (int i = 0; i < playerBoard.childCount; i++)
        {
            if (unlockedBlocks[i] && !playerBlockDamaged[i])
            {
                return false;
            }
        }
        return true;
    }

    void StartLevelUp()
    {
        HealPlayerBoard();

        int availableUpgrades = 0;
        for (int i = 0; i < playerBoard.childCount; i++)
        {
            if (CanUpgradeBlock(i)) availableUpgrades++;
        }

        if (availableUpgrades == 0)
        {
            combatUI.SetActive(false);
            isPlayerTurn = true;
            UnfreezePlayer();
            return;
        }

        isLevelingUp = true;
        picksRemaining = Mathf.Min(2, availableUpgrades);
        RefreshLevelUpSlots();
    }

    void OnPlayerBlockClicked(int index)
    {
        if (isLevelingUp)
        {
            if (!CanUpgradeBlock(index)) return;

            unlockedBlocks[index] = true;
            playerBlockDamaged[index] = false;
            RefreshPlayerBlockColor(index);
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
                    RefreshPlayerBlockColor(i);
                }
                UpdatePlayerHudSize();
                UpdateBandageUI();
                combatUI.SetActive(false);
                isPlayerTurn = true;
                UnfreezePlayer();
            }
        }
        else if (isPlayerTurn && healsRemaining > 0 && unlockedBlocks[index] && playerBlockDamaged[index])
        {
            List<int> pattern = GetHealPatternIndices(index);
            bool healedAny = false;
            foreach (int b in pattern)
            {
                if (unlockedBlocks[b] && playerBlockDamaged[b])
                {
                    playerBlockDamaged[b] = false;
                    healedAny = true;
                }
            }

            for (int i = 0; i < playerBoard.childCount; i++)
            {
                RefreshPlayerBlockColor(i);
            }

            if (healedAny)
            {
                healsRemaining--;
                UpdateBandageUI();
                RefreshInventoryUI();
                ShowMessage("Bandage Applied! (" + healsRemaining + " left)", 1.5f);
            }
        }
    }

    void EnemyAttack()
    {
        if (isBossFight || isGhostFight)
        {
            BossCleaveAttack();
        }
        else
        {
            SingleBlockAttack();
        }

        batAttackCounter++;

        if (isBossFight && batAttackCounter % 2 == 1)
        {
            FortifyBossArmor();
        }
        else if (isGhostFight)
        {
            int aliveCount = 0;
            for (int i = 0; i < enemyBoard.childCount; i++)
            {
                Transform child = enemyBoard.GetChild(i);
                if (child.gameObject.activeSelf && child.GetComponent<Image>().enabled && enemyBlockHP[i] > 0)
                {
                    aliveCount++;
                }
            }

            if (aliveCount > 6 && batAttackCounter % 2 == 1)
            {
                LifestealEnemyBlock();
            }
            else if (batAttackCounter % 2 == 0)
            {
                FortifyBossArmor();
            }

            PhaseShiftGhostBoard();
        }
        else if (isBatFight && batAttackCounter % 2 == 1)
        {
            LifestealEnemyBlock();
        }
    }

    void SingleBlockAttack()
    {
        List<int> alivePlayerBlocks = new List<int>();
        for (int i = 0; i < playerBoard.childCount; i++)
        {
            if (unlockedBlocks[i] && !playerBlockDamaged[i])
            {
                alivePlayerBlocks.Add(i);
            }
        }

        if (alivePlayerBlocks.Count > 0)
        {
            int target = alivePlayerBlocks[Random.Range(0, alivePlayerBlocks.Count)];
            playerBlockDamaged[target] = true;
            RefreshPlayerBlockColor(target);
        }
    }

    void BossCleaveAttack()
    {
        List<int> alivePlayerBlocks = new List<int>();
        for (int i = 0; i < playerBoard.childCount; i++)
        {
            if (unlockedBlocks[i] && !playerBlockDamaged[i])
            {
                alivePlayerBlocks.Add(i);
            }
        }

        if (alivePlayerBlocks.Count == 0) return;

        int primary = alivePlayerBlocks[Random.Range(0, alivePlayerBlocks.Count)];
        playerBlockDamaged[primary] = true;
        RefreshPlayerBlockColor(primary);

        int r = primary / 6;
        int c = primary % 6;
        List<int> neighbors = new List<int>();
        if (r > 0) neighbors.Add(primary - 6);
        if (r < 3) neighbors.Add(primary + 6);
        if (c > 0) neighbors.Add(primary - 1);
        if (c < 5) neighbors.Add(primary + 1);

        if (neighbors.Count > 0)
        {
            int secondary = neighbors[Random.Range(0, neighbors.Count)];
            if (unlockedBlocks[secondary] && !playerBlockDamaged[secondary])
            {
                playerBlockDamaged[secondary] = true;
                RefreshPlayerBlockColor(secondary);
            }
        }
    }

    void FortifyBossArmor()
    {
        List<int> redIndices = new List<int>();
        for (int i = 0; i < enemyBoard.childCount; i++)
        {
            Transform child = enemyBoard.GetChild(i);
            if (child.gameObject.activeSelf && child.GetComponent<Image>().enabled && enemyBlockHP[i] == 1)
            {
                redIndices.Add(i);
            }
        }

        if (redIndices.Count > 0)
        {
            int pick = redIndices[Random.Range(0, redIndices.Count)];
            enemyBlockHP[pick] = 2;
            RefreshEnemyBlockColor(pick);
        }
    }

    void PhaseShiftGhostBoard()
    {
        List<int> activeIndices = new List<int>();
        List<int> currentHPs = new List<int>();

        for (int i = 0; i < enemyBoard.childCount; i++)
        {
            Transform child = enemyBoard.GetChild(i);
            if (child.gameObject.activeSelf && child.GetComponent<Image>().enabled)
            {
                activeIndices.Add(i);
                currentHPs.Add(enemyBlockHP[i]);
            }
        }

        for (int i = 0; i < currentHPs.Count; i++)
        {
            int rand = Random.Range(i, currentHPs.Count);
            int temp = currentHPs[i];
            currentHPs[i] = currentHPs[rand];
            currentHPs[rand] = temp;
        }

        for (int i = 0; i < activeIndices.Count; i++)
        {
            int idx = activeIndices[i];
            enemyBlockHP[idx] = currentHPs[i];
            RefreshEnemyBlockColor(idx);
        }
    }

    void LifestealEnemyBlock()
    {
        List<int> damagedIndices = new List<int>();
        for (int i = 0; i < enemyBoard.childCount; i++)
        {
            Transform child = enemyBoard.GetChild(i);
            if (child.gameObject.activeSelf)
            {
                Image img = child.GetComponent<Image>();
                if (img.enabled && enemyBlockHP[i] == 0) damagedIndices.Add(i);
            }
        }

        if (damagedIndices.Count > 0)
        {
            int randIdx = damagedIndices[Random.Range(0, damagedIndices.Count)];
            enemyBlockHP[randIdx] = 1;
            RefreshEnemyBlockColor(randIdx);
        }
    }
}