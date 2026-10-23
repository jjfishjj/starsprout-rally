# StarSprout Rally（星芽拉力賽）

一款以經典道具型卡丁車競速節奏為靈感、但角色、世界觀、名稱與美術皆為原創的 Unity 6 MVP。

## 執行

1. 先在 Unity Hub 登入並啟用有效的 Personal 或其他 Unity 授權。
2. 用 Unity Hub 以 Unity `6000.0.32f1`（或相容的 Unity 6 版本）開啟此資料夾。
3. 等待第一次編譯，開啟 `Assets/Scenes/Main.unity` 後按 Play，再按「開始比賽」。

若場景未自動生成，使用選單 `StarSprout > 重建 MVP 場景`。

### 建置 Windows 版本

在 Unity 選單選擇 `StarSprout > 建置 Windows 版本`。完成後執行檔位於 `Builds/Windows/StarSproutRally.exe`。

## 操作與內容

- WASD / 方向鍵：加速、倒車、轉向
- Shift：漂移；成功持續漂移後放開可獲得短暫加速
- Space：煞車
- E：使用道具
- R：回到最近通過的檢查點
- 四種原創道具：星芽渦輪、脈衝球、螢光地雷、泡泡護盾
- 一名玩家、三名 AI、三圈、即時排名與計時、開始與結算 UI
- 月瓣森林賽道、發光護欄與起跑門、四名星芽車手、輪胎／護盾／加速視覺效果

## 設計界線

專案未包含任何 Final Fantasy / Chocobo 的角色、名稱、音樂、模型、貼圖或其他美術資產。所有視覺均由 Unity 基本幾何體和原創配色即時生成。
