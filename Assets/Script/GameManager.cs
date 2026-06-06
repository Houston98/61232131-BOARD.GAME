using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq; // --- 為了使用資料排序功能 ---

public class GameManager : MonoBehaviour
{
    [Header("不同造型的棋子設定")]
    public GameObject[] playerPrefabs; // 3D 棋子模型 Prefab

    [Header("UI 列表設定")]
    public GameObject playerItemPrefab;   // 左側玩家資訊列的 Prefab
    public Transform playerListContainer; // PlayerListPanel 的 Transform (掛載 Vertical Layout Group 的那個)
    public Sprite[] playerSprites;        // 2D 角色頭像圖片 (順序需與 Prefabs 一致)
    public GameObject rollButton;         // 擲骰子按鈕

    [Header("生成位置設定")]
    public Transform[] startPositions;

    [Header("遊戲狀態")]
    public bool isGameOver = false; // <-- 紀錄遊戲是否結束
    public List<GameObject> activePlayers = new List<GameObject>();
    private List<PlayerUIItem> uiItems = new List<PlayerUIItem>(); // 儲存產生的 UI 項目
    private int currentPlayerIndex = 0;

    public MapData mapData;

    [Header("結算畫面 UI ")]
    public GameObject endgamePanel; // 結算面板的空物件
    public Image[] rankImages;      // 長度設為 3 (依序放第 1, 2, 3 名的 Image)
    public Text[] rankTexts;        // 長度設為 3 (依序放第 1, 2, 3 名的 Text)

    // --- 定義一個用來排序的暫存資料結構 ---
    private class PlayerResult
    {
        public string name;
        public int money;
        public Sprite icon;
        public bool isGuaranteedFirst; // 是否為踩到終點的絕對第一名
    }

    // 定義四個角落的偏移數值
    private Vector3[] offsets = new Vector3[]
    {
        new Vector3(-0.25f, 0, 0.25f),  // 左上
        new Vector3(0.25f, 0, 0.25f),   // 右上
        new Vector3(-0.25f, 0, -0.25f), // 左下
        new Vector3(0.25f, 0, -0.25f)   // 右下
    };

    public void StartGame(int totalCount)
    {
        // 1. 清除舊棋子與舊 UI
        foreach (GameObject p in activePlayers) { Destroy(p); }
        activePlayers.Clear();

        foreach (var item in uiItems) { if (item != null) Destroy(item.gameObject); }
        uiItems.Clear();

        // 2. 生成 3D 棋子與對應 UI
        for (int i = 0; i < totalCount; i++)
        {
            // --- A. 生成 3D 棋子 ---
            Vector3 spawnPos = startPositions[0].position + offsets[i];
            GameObject newPlayer = Instantiate(playerPrefabs[i], spawnPos, Quaternion.identity);
            PlayerMovement moveScript = newPlayer.GetComponent<PlayerMovement>();

            if (moveScript != null)
            {
                moveScript.isAI = (i != 0);
                moveScript.playerName = (i == 0) ? "玩家 1" : "電腦 " + i;
                moveScript.myOffset = offsets[i];
                moveScript.playerIndex = i; // <-- 讓棋子記住自己的編號是 i
            }
            activePlayers.Add(newPlayer);

            // --- B. 生成左側 UI 項目 ---
            GameObject itemGo = Instantiate(playerItemPrefab, playerListContainer);
            PlayerUIItem uiScript = itemGo.GetComponent<PlayerUIItem>();

            if (uiScript != null)
            {
                // <-- 剛開始遊戲時，顯示初始金額
                if (moveScript != null) uiScript.moneyText.text = "$" + moveScript.startingMoney;
                uiScript.nameText.text = (i == 0) ? "玩家 1" : "電腦 " + i;
                // 分配頭像圖片
                if (i < playerSprites.Length) uiScript.playerIcon.sprite = playerSprites[i];
                // 預設關閉箭頭
                uiScript.arrow.SetActive(false);

                if (uiScript.eliminateImage != null) uiScript.eliminateImage.SetActive(false); //遊戲剛開始時，確保 X 是隱藏的

                uiItems.Add(uiScript);
            }
        }

        // 3. 設定初始回合 (從玩家 1 開始)
        SetTurn(0);
        Debug.Log($"遊戲開始：已生成 {totalCount} 名玩家與 UI 列表。");
    }

    /// <summary>
    /// Start is called on the frame when a script is enabled just before
    /// any of the Update methods is called the first time.
    /// </summary>
    void Start()
    {
        // 遊戲開始時，隱藏結算畫面
        if (endgamePanel != null) endgamePanel.SetActive(false);
    }

    public RealPhysicsDice diceScript; // 拖入場景中的骰子

    // 由 PlayerMovement 移動結束後呼叫
    public void NextTurn()
    {
        if (isGameOver) return; // <-- 遊戲結束就不執行回合

        // 計算下一個人的 index
        int nextIndex = (currentPlayerIndex + 1) % activePlayers.Count;
        SetTurn(nextIndex);
    }

    public void SetTurn(int index)
    {
        if (isGameOver) return; // <-- 遊戲結束就不執行回合

        currentPlayerIndex = index;

        // 1. 更新 UI 箭頭與亮度
        for (int i = 0; i < uiItems.Count; i++)
        {
            uiItems[i].arrow.SetActive(i == index);
            uiItems[i].playerIcon.color = (i == index) ? Color.white : new Color(0.5f, 0.5f, 0.5f);
        }

        // 2. 指派目前的棋子給骰子腳本
        diceScript.player = activePlayers[index].GetComponent<PlayerMovement>();

        // 3. 判斷玩家類型
        if (index == 0)
        {
            rollButton.SetActive(true); // 真人回合，顯示按鈕
        }
        else
        {
            rollButton.SetActive(false); // 電腦回合，隱藏按鈕
            StartCoroutine(AICustomRoutine()); // 執行電腦自動動作
        }
    }

    System.Collections.IEnumerator AICustomRoutine()
    {
        Debug.Log($"電腦 {currentPlayerIndex} 思考中...");
        yield return new WaitForSeconds(1.5f); // 模擬電腦思考時間

        // 電腦自動執行擲骰
        diceScript.RollDice();
    }

    public void UpdateMoneyUI(int index, int currentMoney)
    {
        // 防呆檢查，確保 index 沒有超出 UI 陣列範圍
        if (index >= 0 && index < uiItems.Count)
        {
            uiItems[index].moneyText.text = "$" + currentMoney;
        }
    }

    public void TriggerGameOver(int loserIndex)
    {
        isGameOver = true; // 標記遊戲結束，阻斷其他迴圈
        Debug.Log($"玩家 {loserIndex} 破產了！遊戲直接結束！");

        // 1. 打開該名破產玩家 UI 上的 X 圖案
        if (loserIndex >= 0 && loserIndex < uiItems.Count)
        {
            if (uiItems[loserIndex].eliminateImage != null)
            {
                uiItems[loserIndex].eliminateImage.SetActive(true);
            }
        }

        // 2. 隱藏擲骰子按鈕，不讓玩家繼續操作
        if (rollButton != null) rollButton.SetActive(false);

        // 呼叫結算畫面，因為是破產，所以沒有絕對第一名 (傳入 -1)
        ShowEndgameRanking(-1);
    }

    // --- 處理抵達終點的勝利邏輯 ---
    public void TriggerVictory(int winnerIndex)
    {
        isGameOver = true; // 標記遊戲結束，阻斷其他迴圈
        Debug.Log($"恭喜玩家 {winnerIndex} 率先抵達終點！遊戲結束！");

        // 隱藏擲骰子按鈕
        if (rollButton != null) rollButton.SetActive(false);

        // 呼叫結算畫面，傳入抵達終點的絕對第一名
        ShowEndgameRanking(winnerIndex);
    }

    private void ShowEndgameRanking(int guaranteedWinnerIndex)
    {
        // 1. 蒐集所有玩家目前的資料
        List<PlayerResult> results = new List<PlayerResult>();
        for (int i = 0; i < activePlayers.Count; i++)
        {
            PlayerMovement pm = activePlayers[i].GetComponent<PlayerMovement>();
            results.Add(new PlayerResult
            {
                name = pm.playerName,
                money = pm.currentMoney,
                icon = playerSprites[i],
                isGuaranteedFirst = (i == guaranteedWinnerIndex) // 如果你是踩到終點的人，這個會是 true
            });
        }

        // 2. 核心邏輯：進行多重條件排序 (LINQ)
        // 規則：先比誰是絕對第一 -> 再比錢多 -> 再用 Random 抽籤解決平手 (不得重複)
        results = results
            .OrderByDescending(p => p.isGuaranteedFirst)
            .ThenByDescending(p => p.money)
            .ThenBy(p => UnityEngine.Random.value)
            .ToList();

        // 3. 打開結算 UI 面板
        if (endgamePanel != null) endgamePanel.SetActive(true);

        // 4. 依序填入名次資料
        for (int i = 0; i < 3; i++) // 迴圈跑 1~3 名
        {
            if (i < results.Count)
            {
                // 如果有這個名次的玩家 (打開圖片跟文字)
                if (rankImages[i] != null) rankImages[i].gameObject.SetActive(true);
                if (rankTexts[i] != null) rankTexts[i].gameObject.SetActive(true);

                // 填入資料
                if (rankImages[i] != null) rankImages[i].sprite = results[i].icon;
                if (rankTexts[i] != null) rankTexts[i].text = $"{results[i].name}\n${results[i].money}";
            }
            else
            {
                // 如果是 2 人遊戲，迴圈跑到 i=2 (第三名) 時，就會把組件關掉從缺
                if (rankImages[i] != null) rankImages[i].gameObject.SetActive(false);
                if (rankTexts[i] != null) rankTexts[i].gameObject.SetActive(false);
            }
        }
    }
}