using UnityEngine;
using System.Collections;

public class PlayerMovement : MonoBehaviour
{
    [Header("角色狀態")]
    public string playerName;
    public bool isAI; // 由 GameManager 生成時自動設定
    private bool isMoving = false;
    private int currentTileIndex = 0; // 紀錄目前在哪一格

    [Header("地圖資料")]
    public MapData mapData; // 連結地圖資料

    [Header("移動設定")]
    public float moveSpeed = 5f;    // 移動速度
    public float pauseTime = 0.2f; // 每到一格停頓的時間

    [Header("排隊設定")]
    public Vector3 myOffset; // 這隻棋子專屬的偏移位置

    // --- 給骰子腳本或 GameManager 呼叫的入口 ---
    public void StartMove(int steps)
    {
        if (isMoving) return;
        StartCoroutine(MoveRoutine(steps));
    }

    IEnumerator MoveRoutine(int steps)
    {
        isMoving = true;

        // --- 核心修正 1：處理方向與絕對步數 ---
        int direction = (steps >= 0) ? 1 : -1;  // 判斷是前進還是後退
        int absSteps = Mathf.Abs(steps);        // 轉為絕對值讓 for 迴圈正常執行

        for (int i = 0; i < absSteps; i++)
        {
            // --- 核心修正 2：安全的陣列輪迴計算 ---
            if (direction == 1)
            {
                currentTileIndex = (currentTileIndex + 1) % mapData.tileList.Count;
            }
            else
            {
                // 後退：加上 mapData.tileList.Count 避免產生負數索引報錯
                currentTileIndex = (currentTileIndex - 1 + mapData.tileList.Count) % mapData.tileList.Count;
            }

            // 2. 取得目標格座標並維持高度
            Vector3 targetPos = mapData.tileList[currentTileIndex].position;
            targetPos.y = transform.position.y;

            // --- 加上這隻棋子的專屬偏移量 ---
            targetPos += myOffset;
            targetPos.y = transform.position.y;

            while (Vector3.Distance(transform.position, targetPos) > 0.01f)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    targetPos,
                    moveSpeed * Time.deltaTime
                );
                yield return null;
            }
            yield return new WaitForSeconds(pauseTime);
        }

        isMoving = false;
        Debug.Log($"{playerName} 抵達第 {currentTileIndex} 格");

        // 5. 檢查格子效果
        CheckTileEffect();
    }

    private void CheckTileEffect()
    {
        TileProperty currentTile = mapData.tileList[currentTileIndex].GetComponent<TileProperty>();

        if (currentTile != null && currentTile.data != null)
        {
            TileData data = currentTile.data;

            switch (data.effectType)
            {
                case TileEffectType.MoveSteps:
                    int stepsToMove = data.isRandomSteps ? UnityEngine.Random.Range(1, 4) : data.steps;

                    // --- 核心修正 3：防呆機制 ---
                    if (stepsToMove != 0) // 避免抽到 0 步造成無窮迴圈
                    {
                        Debug.Log($"{playerName} 觸發移動效果：{stepsToMove} 步");
                        StartCoroutine(MoveRoutine(stepsToMove));
                    }
                    break;

                case TileEffectType.Teleport:
                    int targetIndex = data.isRandomTeleport ? UnityEngine.Random.Range(0, mapData.tileList.Count) : data.targetTileIndex;
                    Debug.Log($"{playerName} 觸發傳送，目標索引：{targetIndex}");
                    TeleportTo(targetIndex);
                    break;
            }
        }
    }

    public void TeleportTo(int targetIndex)
    {
        if (targetIndex < 0 || targetIndex >= mapData.tileList.Count)
        {
            Debug.LogError("傳送目標超出地圖範圍！");
            return;
        }

        currentTileIndex = targetIndex;
        Vector3 targetPos = mapData.tileList[currentTileIndex].position + myOffset;
        targetPos.y = transform.position.y;
        transform.position = targetPos;

        Debug.Log($"{playerName} 已傳送至第 {currentTileIndex} 格");
    }
}