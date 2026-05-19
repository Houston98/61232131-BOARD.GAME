using UnityEngine;
using System.Collections;

public class PlayerMovement : MonoBehaviour
{
    [Header("地圖資料")]
    public MapData mapData; // 連結先前做好的 MapData

    [Header("移動設定")]
    public float moveSpeed = 5f;    // 移動速度
    public float pauseTime = 0.2f; // 每到一格停頓的時間

    private int currentTileIndex = 0; // 紀錄目前在哪一格
    private bool isMoving = false;

    // --- 給骰子腳本呼叫的入口 ---
    public void StartMove(int steps)
    {
        if (isMoving) return;
        StartCoroutine(MoveRoutine(steps));
    }

    IEnumerator MoveRoutine(int steps)
    {
        isMoving = true;

        // --- 核心修正 1：處理正負數與移動方向 ---
        int direction = (steps >= 0) ? 1 : -1;  // 判斷是往前(1)還是退後(-1)
        int absSteps = Mathf.Abs(steps);        // 把步數轉為絕對值，讓 for 迴圈能正常跑

        for (int i = 0; i < absSteps; i++)
        {
            // --- 核心修正 2：安全的陣列輪迴計算 ---
            if (direction == 1)
            {
                // 前進
                currentTileIndex = (currentTileIndex + 1) % mapData.tileList.Count;
            }
            else
            {
                // 後退：加上地圖總長度，避免退到起點前變成負數而報錯
                currentTileIndex = (currentTileIndex - 1 + mapData.tileList.Count) % mapData.tileList.Count;
            }

            // 2. 取得目標格子的座標
            Vector3 targetPos = mapData.tileList[currentTileIndex].position;

            // 為了不讓棋子陷進地板，我們微調 Y 軸（高度）
            targetPos.y = transform.position.y;

            // 3. 平滑移動到該格子
            while (Vector3.Distance(transform.position, targetPos) > 0.01f)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    targetPos,
                    moveSpeed * Time.deltaTime
                );
                yield return null; // 等待下一幀
            }

            // 4. 到達該格，稍微停頓一下增加節奏感
            yield return new WaitForSeconds(pauseTime);
        }

        isMoving = false;
        Debug.Log($"玩家抵達第 {currentTileIndex} 格");

        // 5. 檢查格子效果 (把判斷獨立成一個方法，讓程式碼更乾淨)
        CheckTileEffect();
    }

    private void CheckTileEffect()
    {
        TileProperty currentTile = mapData.tileList[currentTileIndex].GetComponent<TileProperty>();

        if (currentTile != null && currentTile.data != null)
        {
            TileData data = currentTile.data; // 取得 ScriptableObject 資料

            switch (data.effectType)
            {
                case TileEffectType.MoveSteps:
                    int stepsToMove = data.isRandomSteps ? UnityEngine.Random.Range(1, 4) : data.steps;

                    // --- 核心修正 3：防呆機制 ---
                    if (stepsToMove != 0) // 避免設定錯誤導致步數為 0，引發無限迴圈
                    {
                        Debug.Log($"觸發移動效果：{stepsToMove} 步");
                        StartCoroutine(MoveRoutine(stepsToMove)); // 再次執行移動
                    }
                    break;

                case TileEffectType.Teleport:
                    int targetIndex = data.isRandomTeleport ? UnityEngine.Random.Range(0, mapData.tileList.Count) : data.targetTileIndex;
                    Debug.Log($"觸發傳送效果，目標索引：{targetIndex}");
                    TeleportTo(targetIndex); // 執行傳送方法
                    break;
            }
        }
    }

    public void TeleportTo(int targetIndex)
    {
        // 1. 安全檢查：確保索引在地圖範圍內
        if (targetIndex < 0 || targetIndex >= mapData.tileList.Count)
        {
            Debug.LogError("傳送目標超出地圖範圍！");
            return;
        }

        // 2. 更新當前的格子索引
        currentTileIndex = targetIndex;

        // 3. 取得目標格子的座標並直接「瞬移」過去
        Vector3 targetPos = mapData.tileList[currentTileIndex].position;
        targetPos.y = transform.position.y; // 保持原本的高度
        transform.position = targetPos;

        Debug.Log($"玩家已傳送至第 {currentTileIndex} 格");
    }
}