JX 通用儲存第一階段正式包
7 Days to Die V3.0.1(b4)
Beta v0.7.7

第一階段固定八種
1. 木儲存箱
2. 鐵儲存箱
3. 鋼儲存箱
4. 不鏽鋼冰箱
5. 大型玻璃冷凍櫃
6. 小飲料冰櫃
7. 復古冰箱
8. 製冰機

統一功能
- 工作台可製造。
- 可放置使用。
- 領地石範圍內長按E收回。
- 每種450格。
- 每頁10欄×9列＝90格。
- 共5頁。
- 左右箭頭翻頁。
- 滑鼠滾輪翻頁。
- 遊戲原整理按鈕整理目前頁。
- 「全整」整理完整450格。
- 整理通知合併，避免嚴重停頓。
- 渲染期間封鎖原生後端覆蓋。
- 完整450格快照保護。
- 翻頁不刪物品。

官方模型與圖示策略
這版不猜死所有官方內部名稱。

執行INSTALL.cmd時，安裝器會讀取：
7 Days To Die\Data\Config\blocks.xml

然後自動尋找：
- 官方木箱
- 官方鐵箱
- 官方鋼箱
- 官方不鏽鋼冰箱
- 官方大型玻璃冷凍櫃
- 官方小飲料冰櫃
- 官方復古冰箱
- 官方製冰機

圖示規則：
- 直接使用官方物件時，沿用官方圖示。
- 建立玩家儲存版本時，CustomIcon指向偵測到的官方來源。
- 本版沒有加入任何自繪PNG。
- 因此第一階段圖示全部維持官方來源與統一原版風格。

安全偵測
若某一種官方名稱在你的版本中找不到：
- 只略過那一種。
- 不會寫入不存在的Extends來源。
- 不會因單一名稱猜錯而讓整個遊戲啟動失敗。
- 安裝畫面會標示「未找到，已安全略過」。

安裝完成後查看：
Mods\JX_UniversalStorage_450_Paging\FIRST_PHASE_DETECTION.txt

其中會列出：
- 每種設備偵測到的官方內部名稱。
- 實際產生幾個工作台配方。
- 哪一種因找不到來源而被略過。

安裝
1. 備份存檔。
2. 完全關閉遊戲。
3. 解壓ZIP。
4. 開啟JX_UniversalStorage_450_Paging資料夾。
5. 執行INSTALL.cmd。
6. 必須看到：
   安裝完成！
   INSTALL COMPLETE.
7. 關閉EAC啟動遊戲。

F1必須看到
[JXUniversalStorage] Loaded v0.5.0.

工作台搜尋
- 木儲存箱
- 鐵儲存箱
- 鋼儲存箱
- 冰箱
- 冷凍櫃
- 飲料冰櫃
- 復古冰箱
- 製冰機

配方原則
- 木箱、鐵箱：基礎材料。
- 鋼箱：鍛鋼與機械零件。
- 冰箱類：鍛鐵／鍛鋼、機械零件、電器零件、短鐵管、廢塑料。
- 全部在工作台製造。
- 沒有技能或設計圖鎖定。

第一輪測試
1. 先看FIRST_PHASE_DETECTION.txt，確認產生數量。
2. 工作台逐一搜尋八種名稱。
3. 每種先製造一個。
4. 放置後確認1/5。
5. 第1頁放測試物品。
6. 翻到空白第2頁再回第1頁。
7. 物品必須完整保留。
8. 測試箭頭、滾輪、整理與全整。
9. 關箱重開。
10. 退出世界再進入。
11. 長按E確認能收回。

重要
- 核心沿用已實機成功的v0.3.4渲染隔離與快照保護。
- 新增官方模型偵測與六種家電／鋼箱玩家版，仍需實機測試。
- 測試完成前不要放入唯一的重要物品。


v0.5.1 兩項重要修正

一、八種物件固定繁體中文名稱
安裝器會依照實際偵測到的官方輸出Key重新產生Localization.txt：

1. 木儲存箱
2. 鐵儲存箱
3. 鋼儲存箱
4. 不鏽鋼冰箱
5. 大型玻璃冷凍櫃
6. 小飲料冰櫃
7. 復古冰箱
8. 製冰機

這些名稱會顯示於：
- 工作台製作清單
- 背包物品
- 快捷欄物品
- 可放置方塊名稱

二、整理容器物資消失修正

使用者實機日誌證實舊版流程：
- 整理前14組物品。
- 全450格整理完成時仍是14組。
- 接著原生SetSlots爆出451個Tile通知。
- 後端被覆蓋成1組。
- 再被覆蓋成0組。

v0.5.1處理方式：
- 完全停用危險的原生StackSortUtil＋SetSlots寫入流程。
- 不再逐格呼叫SetItem／UpdateSlot。
- 整理前先複製完整450格快照。
- 只在記憶體內重新排列非空堆疊。
- 不合併、不拆分、不改數量。
- 直接寫入TEFeatureStorage.itemsArr後端欄位。
- 只標記一次Modified。
- 寫入後重新讀取並比較物品組數。
- 若驗證失敗，立即還原整理前完整快照。
- 若找不到安全後端欄位，直接取消整理，絕不冒險刪物品。

正常F1整理紀錄：
[JXUniversalStorage][SafeSort] Direct backend field=itemsArr.
[JXUniversalStorage][SafeSort] Safe 450-slot sort completed. directFieldWrite=True, stackMerging=False, occupiedBefore=數量, occupiedAfter=相同數量, page=1/5.

不應再看到：
Coalesced 451 tile notifications
occupiedBefore=14後突然occupied=1或0

測試前
舊版已被整理刪除的物資無法由MOD自動復原。
請先使用測試物品，不要立即放唯一的重要物資。

測試方式
1. 放入至少15種不同測試物品。
2. 記下整理前共有幾格非空。
3. 按遊戲原「整理容器」。
4. 再按「全整」。
5. 兩次整理後非空物品數必須相同。
6. 翻遍1/5～5/5。
7. 關箱重開。
8. 退出世界後重進。
9. F1必須顯示occupiedBefore與occupiedAfter相同。


v0.5.2 三項實機問題修正

一、中日韓英多國語言

支援欄位：
- English
- 日本語
- 한국어
- 简体中文
- 繁體中文

上一版的Localization.txt把CSV標頭與所有欄位都加上雙引號。
遊戲沒有辨識該格式，因此啟動日誌完全沒有出現：
Loading localization from mod: JX_UniversalStorage_450_Paging

v0.5.2改成遊戲相容的無引號CSV，並在安裝時檢查標頭。
繁體中文名稱：
木儲存箱
鐵儲存箱
鋼儲存箱
不鏽鋼冰箱
大型玻璃冷凍櫃
小型飲料冷櫃
復古冰箱
製冰機

二、其他頁面使用全整後再按整理容器會減少物資

v0.5.1的全整日誌雖然顯示occupiedBefore=9與occupiedAfter=9，
但後面仍會出現：
Coalesced 451 tile notifications
接著9組變1組，再變0組。

根因有兩層：
1. SortAllStorageSlots開頭仍呼叫CommitVisiblePage。
2. 一般後端寫入仍優先呼叫TEFeatureStorage.SetSlots。
兩者都會產生450格逐格通知。

v0.5.2：
- SortAllStorageSlots不再呼叫CommitVisiblePage。
- 所有450格後端寫入只允許直接寫itemsArr。
- 不再呼叫SetSlots、SetItem或逐格UpdateSlot。
- 找不到安全欄位就取消操作，絕不冒險刪物資。
- 實體後端改為10×45＝450格，UI仍只顯示10×9＝90格。
- 修正存檔中450格資料與載入時90格資料尺寸不一致的問題。

三、非第一頁無法使用整理容器

v0.5.1已經寫好SortPressed攔截器，
但InitMod漏掉JXStorageSortRuntimePatch.Install(harmony)，所以根本沒啟動。

v0.5.2：
- 正式安裝原版整理按鈕攔截器。
- 攔截SortPressed、SortButton_OnPress、BtnSort_OnPress、btnSort_OnPress。
- 第1～5頁按原版整理容器都會執行同一套安全450格整理。
- 原版整理按鈕在所有頁面保持可用。
- 整理完成後統一回到第1頁。

F1正確啟動訊息：
[JXUniversalStorage] Loaded v0.5.2.
[JXUniversalStorage][Sort] SortPressed targets=大於0.

按原版整理或全整後應看到：
[JXUniversalStorage][SafeSort] Direct backend field=itemsArr.
[JXUniversalStorage][SafeSort] Safe 450-slot sort completed.
occupiedBefore與occupiedAfter必須相同。

不應再看到：
Coalesced 451 tile notifications
ForceSetItemStack引發HandleLootSlotChangedEvent NullReferenceException
物資從9組變1組再變0組

重要遷移提醒
日誌已顯示部分舊容器存檔發生TEFeatureStorage size validation錯誤。
那代表舊版曾把450格資料寫入只按90格載入的容器。
v0.5.2已把實體後端統一改成450格以防止之後再發生。
已經被舊版覆蓋或清空的物資無法由MOD自動復原。
首次測試請使用測試物品。


v0.5.3 真正根因修正

一、為什麼v0.5.2仍顯示JXRetroFridgePlayer
V3.0.1(b4)的遊戲程式實際掃描：
<Mod資料夾>\Localization.csv

前兩版卻把語言檔放在：
<Mod資料夾>\Config\Localization.txt

所以檔案內容即使正確，遊戲也完全不會載入。
v0.5.3會在MOD根目錄產生Localization.csv，且使用UTF-8無BOM。

繁體中文固定名稱：
木儲存箱
鐵儲存箱
鋼儲存箱
不鏽鋼冰箱
大型玻璃冷凍櫃
小飲料冰櫃
復古冰箱
製冰機

二、為什麼仍出現451次通知與物資變少
V3.0.1(b4)真正的「整理容器」方法是：
XUiC_ContainerStandardControls.Sort

v0.5.2只找到並攔截：
XUiC_BagContainer.btnSort_OnPress
這是背包側的整理處理，不是儲物容器本身。
因此原版容器整理仍會執行450次UpdateSlot，產生451次通知，
再用單一可見頁覆蓋完整450格資料。

v0.5.3在啟動時直接取得並Harmony攔截XUiC_ContainerStandardControls.Sort。
只要450格容器開啟：
- 原版整理方法完全不執行。
- 第1至第5頁按整理容器都改走安全450格全域整理。
- 整理後回第1頁。
- occupiedBefore與occupiedAfter必須相同。

F1應出現：
[JXUniversalStorage] Loaded v0.5.3.
[JXUniversalStorage][Sort] Patched XUiC_ContainerStandardControls.Sort.

按整理容器時應出現：
[JXUniversalStorage][Sort] Intercepted XUiC_ContainerStandardControls.Sort on page X/5.
[JXUniversalStorage][SafeSort] Safe 450-slot sort completed.

不應再出現：
Coalesced 451 tile notifications

三、舊容器注意
啟動日誌若出現TEFeatureStorage failed size validation，
代表該物件是v0.5.1或更早建立的90格舊測試容器。
請先取空或拆除舊測試容器，安裝v0.5.3後重新製造並放置新容器。
已經被舊版清空的物資無法自動復原。


v0.5.4 實機日誌根因修正

一、名稱仍顯示 JXIceMachinePlayer

v0.5.3雖然在MOD根目錄產生Localization.csv，
但實機啟動日誌仍完全沒有：
Loading localization from mod: JX_UniversalStorage_450_Paging

因此v0.5.4不再把中文名稱成敗交給檔案掃描。

DLL會直接攔截遊戲Localization字串查詢，只處理本MOD自己的Key：
- JXSteelStoragePlayer
- JXStainlessFridgePlayer
- JXLargeGlassFreezerPlayer
- JXCommercialFreezerPlayer
- JXSmallDrinkCoolerPlayer
- JXRetroFridgePlayer
- JXIceMachinePlayer
- 上述Desc說明Key

支援：
- English
- 日本語
- 한국어
- 简体中文
- 繁體中文

即使日誌仍沒有顯示Loading localization from mod，
遊戲介面也應顯示目前語言的正式名稱。

繁體中文：
鋼儲存箱
不鏽鋼冰箱
大型玻璃冷凍櫃
小飲料冰櫃
復古冰箱
製冰機

二、整理容器看起來失效

v0.5.3日誌顯示：
stackMerging=False

也就是按鈕有被攔截，物資數量也安全，
但只把堆疊移到前面，沒有把相同彈藥或材料合併，
所以與遊戲原本「整理容器」的效果不同。

v0.5.4改為：
1. 複製完整450格。
2. 在記憶體內呼叫遊戲官方StackSortUtil.SortStacks。
3. 允許相同物品正常合併。
4. 不允許原生排序直接寫入容器。
5. 以「物品種類＋品質＋耐久＋模組＋總數」指紋驗證前後內容。
6. 驗證成功才直接寫入itemsArr。
7. 寫入後再次驗證。
8. 任何種類或總數不一致就立即還原完整快照。

正常F1：
[JXUniversalStorage][SafeSort] Native StackSortUtil method=...
[JXUniversalStorage][SafeSort] Safe 450-slot sort completed.
nativeStackSort=True
stackMerging=True（有相同堆疊可合併時）
quantityBefore=與quantityAfter相同

三、整理或翻頁後容器突然清空

v0.5.3實機日誌直接顯示：
Controller ItemStack assignment failed
XUiC_ItemStack.ForceRefreshItemStack
XUiC_LootContainer.HandleLootSlotChangedEvent
NullReferenceException

之後畫面與後端由多組物品變成0。

v0.5.4：
- 完全移除ForceRefreshItemStack呼叫。
- 先設定本頁局部SlotNumber，再更新可見ItemStack。
- 仍保留Refreshing期間的UpdateBackend與HandleSlotChangedEvent封鎖。
- 不允許純畫面刷新反向改寫450格後端。

啟動F1應看到：
[JXUniversalStorage] Loaded v0.5.4.
[JXUniversalStorage][Localization] Runtime lookup targets=大於0.

第一次顯示自訂物件名稱時應看到：
[JXUniversalStorage][Localization] Runtime language=tchinese
JXIceMachinePlayer -> 製冰機

測試
1. 完全退出遊戲。
2. 執行INSTALL.cmd。
3. 建議拆除並重新放置一個全新的製冰機作測試。
4. 開啟後確認標題顯示「製冰機」。
5. 放入多組相同彈藥與不同物資。
6. 按原版整理容器。
7. 相同堆疊應合併，所有總數必須不變。
8. 翻到第2～5頁再按整理。
9. 關閉再重開。
10. 退出世界再進入。


v0.5.5 第2頁格位精確映射修正

一、原本「全整」改成「整理全部5頁」

按鈕現在會依遊戲語言顯示：
- English：Sort All 5 Pages
- 日本語：全5ページ整理
- 한국어：전체 5페이지 정리
- 简体中文：整理全部5页
- 繁體中文：整理全部5頁

意思非常明確：
- 一次整理整個容器的第1～5頁。
- 整理範圍是完整450格。
- 物資整理後由第1頁開始依序排列。
- 遊戲原本的「整理容器」圖示也會執行相同的完整450格整理。

二、第2頁放物資後整理會減少的真正原因

v0.5.4實機日誌出現：
Rendered page 2/5 occupied=0 protectedBackendOccupied=1
Rendered page 2/5 occupied=0 protectedBackendOccupied=2
……
代表物資明明已寫入後端，但第2頁畫面仍是空的。

真正原因：
V3.0.1(b4)實際使用的是：
XUiC_LootContainer.HandleLootSlotChangedEvent(Int32 ItemStack)

舊版只攔截：
XUiC_ItemStackGrid.HandleSlotChangedEvent

因此第2頁畫面第1格送出的本地格號0，
仍被原版寫入後端第1頁第1格，
而不是第2頁第1格的全域格號90。

v0.5.5精確換算：
- 第1頁：本地0～89 → 全域0～89
- 第2頁：本地0～89 → 全域90～179
- 第3頁：本地0～89 → 全域180～269
- 第4頁：本地0～89 → 全域270～359
- 第5頁：本地0～89 → 全域360～449

例如：
第2頁第1格 = 本地0 = 全域90 = 畫面上的第91格。

三、停止延遲通知覆蓋

v0.5.4整理前後雖然顯示：
quantityBefore=6734
quantityAfter=6734

但兩秒後又出現：
Rendered page 1/5 occupied=0
Coalesced 32 tile notifications

這代表整理本身沒有扣除，
而是未攔截的HandleLootSlotChangedEvent在整理畫面刷新後，
又用90格畫面資料覆蓋450格後端。

v0.5.5：
- 直接攔截HandleLootSlotChangedEvent(Int32 ItemStack)。
- 分頁畫面刷新期間完全阻止該事件改寫後端。
- 正常放入／取出時，把本地格號精確換算成全域格號。
- 基底HandleSlotChangedEvent也不再執行原版本地格號寫入。
- 同一幀重複回呼會自動去重。
- 所有寫入仍只使用itemsArr安全直接寫入。

F1正常啟動：
[JXUniversalStorage] Loaded v0.5.5.
[JXUniversalStorage][SlotMap] Patched XUiC_LootContainer.HandleLootSlotChangedEvent(Int32 ItemStack).
[JXUniversalStorage][SlotMap] Exact loot slot targets=1.

第2頁放物資時應看到：
[JXUniversalStorage][SlotMap] Exact page write
page=2/5
local=0
global=90

第2頁第2格：
local=1
global=91

按遊戲原本整理容器時應看到：
Intercepted XUiC_ContainerStandardControls.Sort while viewing page 2/5
sorted all 450 slots and returned to page 1

測試方式
1. 完全退出遊戲。
2. 執行INSTALL.cmd。
3. 使用新放置的復古冰箱測試。
4. 到第2頁。
5. 放入一組數量容易辨認的物資，例如6734。
6. 確認物資立刻顯示在第2頁，而不是第2頁仍空白。
7. 按遊戲原本的「整理容器」。
8. 應回到第1頁，物資仍是6734。
9. 再測「整理全部5頁」按鈕，結果也必須是6734。
10. 關箱重開與退出世界重進後再次確認。

舊版已經被扣除的物資無法自動復原。
首次測試仍請使用測試物資。


v0.5.6 介面與容量定案

- 刪除額外的「全整／整理全部5頁」按鈕。
- 只使用遊戲官方「整理容器」圖示。
- 官方整理容器會安全整理完整5頁、450格，並回到第1頁。
- 不再攔截玩家背包的整理功能。
- 每頁固定10×9＝90格；5頁共450格。
- 冰箱類與鋼儲存箱使用獨立JXPlayerStorage450實體後端，size=10,45。
- 保留v0.5.5第2～5頁精確格位映射與物資總數驗證。

F1應看到：
[JXUniversalStorage] Loaded v0.5.6.
[JXUniversalStorage][Sort] Official container organizer patched
[JXUniversalStorage][Capacity] Locked at 10x9=90 visible slots per page, 5 pages, 450 total slots.

建議用新製造並放置的復古冰箱測試，避免早期24格測試物件保留舊格式。


v0.5.7 不鏽鋼冰箱單項修正

本版只處理：
1. 不鏽鋼冰箱圖示空白。
2. 不鏽鋼冰箱無法用滑鼠拖進10格工具列，只能用鍵盤「裝備」。

根因方向：
舊版使用通用Extends包裝方式建立JXStainlessFridgePlayer，
並把CustomIcon指向官方_Player方塊。
該_Player來源可能沒有可顯示的物品圖示，也沒有完整保留官方
物品格滑鼠操作行為。

v0.5.7處理：
- 安裝時從官方blocks.xml完整複製不鏽鋼玩家冰箱方塊。
- 保留官方滑鼠拖曳、放置、手持、模型、材質與旋轉行為。
- 只替換名稱、描述、耐久、配方與儲存後端。
- 儲存後端維持JXPlayerStorage450＝450格。
- CustomIcon改指向官方場景版不鏽鋼冰箱。
- 不再使用通用Extends包裝建立不鏽鋼冰箱。
- 其他七種容器與整理功能不改動。

安裝後查看：
Mods\JX_UniversalStorage_450_Paging\FIRST_PHASE_DETECTION.txt

應看到：
Stainless refrigerator targeted fix:
- Full official behavior source: 官方_Player來源
- Official icon source: 官方場景版來源
- Storage backend: JXPlayerStorage450
- Generic Extends wrapper: disabled for JXStainlessFridgePlayer

測試：
1. 完全退出遊戲。
2. 執行INSTALL.cmd。
3. 進入世界後先製造一個新的「不鏽鋼冰箱」。
4. 工作台、背包中必須顯示冰箱圖示。
5. 用滑鼠左鍵拖曳到下方10格工具列。
6. 再從工具列拖回背包。
7. 使用工具列放置冰箱。
8. 開啟後確認仍為90格×5頁＝450格。

舊物品：
同名JXStainlessFridgePlayer會使用新版定義，
但第一輪驗證建議使用新製造的冰箱，避免舊物品快取影響判斷。


v0.5.8 官方整理容器同物資合併修正

問題：
官方「整理容器」按下後會排列物品，但多個相同物資仍分散在不同格，
沒有依照目前遊戲的堆疊上限聚集成較少的堆疊。

v0.5.8處理：
1. 複製完整450格快照。
2. 呼叫遊戲StackSortUtil完成官方排序順序。
3. 讀取每個物品目前實際堆疊上限。
4. 相同物品、品質、耐久、模組與資料完全一致時才合併。
5. 支援ZZZZ_StackSizer修改後的目前堆疊上限。
6. 不可堆疊的武器、工具、裝甲與特殊物品維持分開。
7. 合併完成後重新驗證每種物品與總數。
8. 驗證成功才寫入450格後端。
9. 任一總數或物品資料不符就取消並還原整理前快照。

保持不變：
- 只使用官方整理容器按鈕。
- 不鏽鋼冰箱圖示與滑鼠拖入工具列修正。
- 每頁90格，共5頁，總容量450格。
- 第2～5頁精確格位映射。
- 不使用全整額外按鈕。

正常F1：
[JXUniversalStorage] Loaded v0.5.8.
[JXUniversalStorage][SafeSort] Safe 450-slot sort completed.
runtimeMergePass=True
stackMerging=True
mergedSourceStacks=大於0
quantityBefore=與quantityAfter相同


v0.5.9 全部儲存類別統一規則

這不是只針對不鏽鋼冰箱。
以下所有JX分頁儲存容器一律套用：

- 木儲存箱
- 鐵儲存箱
- 鋼儲存箱
- 不鏽鋼冰箱
- 大型玻璃冷凍櫃
- 小型飲料冷櫃
- 復古冰箱
- 製冰機
- 之後加入同一套JX分頁系統的其他儲存容器

介面規則：
- 完全取消自製「全整」按鈕。
- 完全取消「整理全部5頁」文字與功能入口。
- 只保留遊戲官方「整理容器」圖示。
- 玩家背包的官方整理按鈕不受影響。

官方整理容器作用：
- 可在第1～5頁任何頁面按下。
- 整理完整450格，不只目前畫面的90格。
- 使用遊戲官方StackSortUtil排列順序。
- 相同物品依目前堆疊上限集中。
- 不同品質、耐久、模組或資料的裝備不錯誤合併。
- 整理後回到第1頁。
- 整理前後驗證物品內容與總數。
- 驗證失敗立即還原整理前完整快照。

保留：
- 不鏽鋼冰箱圖示與滑鼠拖入工具列修正。
- 繁體中文與多國語言名稱。
- 每頁10×9＝90格。
- 5頁共450格。
- 第2～5頁精確格位映射。
- 防止451次通知風暴與物資減少。

F1啟動應看到：
[JXUniversalStorage] Loaded v0.5.9.
[JXUniversalStorage][Sort] Official container organizer patched globally for all JX paged storage categories.

畫面上不應再看到：
- 全整
- 整理全部5頁
- Sort All 5 Pages


v0.6.0 真正恢復官方「整理容器」

使用者要求的結果：

整理前
第1格：鐵釘4支
第2格：鐵釘2支

按官方「整理容器」後
第1格：鐵釘6支
第2格：清空

而且所有物品會依照遊戲官方的分類與名稱排列整齊。

前版問題
前版呼叫的是 StackSortUtil.SortStacks。
這個方法只負責排序，所以影片中相同物資只是排成一列，
原本分開的數字沒有合併。

v0.6.0 改成直接呼叫 V3.0.1(b4) 官方完整方法：

StackSortUtil.CombineAndSortStacks(ItemStack[], int, PackedBoolArray)

使用方式：
- 完整450格 ItemStack[]。
- startIndex=0，從第1格整理到第450格。
- 先依官方物品堆疊上限合併相同物資。
- 再依官方分類與名稱排序。
- 直接使用 ItemClass.Stacknumber.Value。
- 因此會自動採用 ZZZZ_StackSizer 修改後的堆疊上限。
- 有品質的武器、工具與裝甲依官方規則不會錯誤合併。
- 整理前後仍驗證完整物品內容與總數。
- 驗證不一致時不寫回，保留原始450格資料。

所有JX儲存容器統一：
- 只保留官方「整理容器」圖示。
- 沒有「全整」或「整理全部5頁」。
- 每頁90格。
- 5頁共450格。
- 第2～5頁可正常使用官方整理。
- 整理完成後回到第1頁。
- 保留中文、多國語言、不鏽鋼冰箱圖示與滑鼠拖曳修正。

正常F1：
[JXUniversalStorage] Loaded v0.6.0.
[JXUniversalStorage][OfficialSort] Exact game method invoked:
StackSortUtil.CombineAndSortStacks(ItemStack[], startIndex=0, lockedSlots=null)

整理成功：
[JXUniversalStorage][OfficialSort] Official 450-slot combine-and-sort completed.
sameItemStacksCombined=True
removedPartialStacks=大於0
quantityBefore=與quantityAfter相同


v0.6.1 背包整理按鈕修正

問題：
開啟JX儲存容器時，玩家背包右側的官方整理按鈕沒有反應。

原因：
儲存容器與玩家背包都會呼叫：
XUiC_ContainerStandardControls.Sort

舊版只要偵測到JX儲存容器正在開啟，
就把所有Sort呼叫都視為儲存容器整理並取消原生方法。
因此玩家背包的整理也一起被攔截。

v0.6.1：
- 先辨識Sort控制器真正隸屬於哪個面板。
- 隸屬XUiC_LootContainer：
  攔截並整理JX完整450格。
- 隸屬XUiC_BagContainer或PlayerInventory：
  不攔截，完全執行遊戲官方背包整理。
- 無法確認隸屬關係時：
  預設不攔截，避免再次破壞背包功能。

兩邊功能：
1. 儲存容器整理
   - 使用官方CombineAndSortStacks。
   - 相同物資合併。
   - 分類與名稱排序。
   - 完整5頁450格。
   - 整理後回第1頁。

2. 玩家背包整理
   - 完全使用遊戲官方原生方法。
   - 不經過JX的450格程式。
   - 背包鎖定格、收藏與原本排序規則不變。

F1應看到：
[JXUniversalStorage] Loaded v0.6.1.

第一次按儲存容器整理：
[JXUniversalStorage][SortScope] Active loot-container organizer confirmed.

第一次按玩家背包整理：
[JXUniversalStorage][SortScope] Non-loot organizer detected.
Native backpack organizer is allowed to run unchanged.

測試：
1. 打開任一JX儲存容器。
2. 將背包物品故意打亂。
3. 按背包區域的官方整理按鈕。
4. 背包必須立即依官方方式整理。
5. 再將儲存容器放入兩格相同物資。
6. 按儲存容器區域的官方整理按鈕。
7. 相同物資必須合併，完整450格一起排序。


v0.6.2 十種儲存設備單一主包整合

安裝後只保留一個資料夾：
Mods\JX_UniversalStorage_450_Paging

永久內建十種：
1. 木儲存箱
2. 鐵儲存箱
3. 鋼儲存箱
4. 不鏽鋼冰箱
5. 大型玻璃冷凍櫃
6. 小飲料冰櫃
7. 復古冰箱
8. 製冰機
9. 金屬儲物櫃
10. 綠色矮儲物櫃

共同功能：
- 工作台可製造。
- 官方模型與官方圖示優先。
- 每頁10×9＝90格。
- 5頁共450格。
- 左右箭頭與滑鼠滾輪翻頁。
- 只保留遊戲官方「整理容器」。
- 儲存箱整理與玩家背包整理分開，不互相攔截。
- 同物資依官方規則合併後分類排列。
- 中／英／日／韓／簡中名稱。
- 領地石範圍內可收回。
- 第2～5頁精確格位映射與完整數量驗證。

木箱與鐵箱：
- 已正式內建於本主包。
- 安裝器會移除舊的木箱、鐵箱、木鐵合併獨立版本。
- 不需要再保留任何獨立木箱或鐵箱MOD。

金屬櫃與綠色矮儲物櫃：
- 安裝器直接讀取遊戲官方Data\Config\blocks.xml。
- 優先比對精確官方名稱，再使用嚴格的金屬／綠色櫃體規則。
- 只建立玩家可製造版本，不改地圖原有搜刮櫃。
- 使用獨立JXPlayerStorage450後端。
- 完整複製官方來源的模型、材質、碰撞與放置行為。
- 若某一種官方來源在你的遊戲版本找不到，只安全略過該項，不會讓遊戲啟動失敗。

安裝後查看：
Mods\JX_UniversalStorage_450_Paging\FIRST_PHASE_DETECTION.txt

必須確認：
MetalCabinet = 官方內部名稱
GreenLowCabinet = 官方內部名稱
Generated workbench recipes: 10 / 10

若顯示NOT FOUND，請把FIRST_PHASE_DETECTION.txt傳回來，
就能依你遊戲實際官方名稱做精確補充。

F1：
[JXUniversalStorage] Loaded v0.6.2.


v0.7.0 全官方可製造儲存家具測試版

建立依據：
- 使用者提供的 V3.0.1(b4) 官方 blocks.xml。
- 自動解析直接或繼承 TEFeatureStorage 的官方方塊。
- 排除重複的開啟、空白、破損、隨機輔助及玩家版本。
- 依模型、顏色、偏移、尺寸與放置方式去除完全重複外觀。

本版生成：
- 511 種不重複官方可搜尋外觀。
- 9 個工作台類別選擇器。
- 每個玩家版本皆為5頁。
- 每頁10×9＝90格。
- 總容量450格。
- 官方整理容器。
- 同物資依官方規則合併及排列。
- 玩家背包整理仍完全交還官方。
- 地圖原本的搜刮容器不修改。

製作方式：
1. 在工作台搜尋「櫥櫃」「貨架」「箱子」「保險櫃」「工具箱」
   「冷藏」「垃圾桶」「袋子」或「其他可搜索家具」。
2. 製造對應類別物品。
3. 手持物品時開啟遊戲的形狀／變體選單。
4. 從該類別選擇想要的官方外觀後放置。
5. 放置後即為450格玩家儲存家具。

舊版相容：
- 木儲存箱與鐵儲存箱仍保留原官方方塊及450格容量。
- JXSteelStoragePlayer 等既有自製方塊名稱保留。
- v0.6.2 的 JXGreenLowCabinetPlayer 實際是綠色 Footlocker，
  本版修正顯示名稱為「綠色軍用儲物箱」，避免舊存檔遺失。

明確排除：
- 車輛殘骸及搜刮車輛。
- 馬桶、尿斗、洗臉盆、梳洗盆、水槽、水龍頭。
- 飲水機。
- 咖啡機、飲料機、販賣機、汽水機。
- 烤吐司機、微波爐。
- 看門人／清潔推車。
- 床、床墊。
- 煤氣爐、烤箱、爐具與烤肉爐。
- 特殊工作站、空投、死亡背包、屍體與任務專用容器。

安裝後檢查：
Mods\JX_UniversalStorage_450_Paging\GLOBAL_STORAGE_VERIFICATION.txt

F1：
[JXUniversalStorage] Loaded v0.7.0.

注意：
這是第一次大規模整合版本。XML、來源與資料安全已完成靜態驗證；
實際模型放置、變體選單及每一種多方塊家具仍需遊戲內分批測試。


v0.7.1 安裝器解析修正

v0.7.0 問題：
Verify_GlobalStorage_Sources.ps1 的 $RequiredSources 陣列最後一項後方
保留了一個逗號：

    "cntFootlockerClosedGreen",
)

Windows PowerShell 5.1 會回報：
',' 後面遺失運算式。
MissingExpressionAfterToken

v0.7.1 修正：
- 移除陣列最後一項後面的逗號。
- 官方來源驗證內容與511種外觀清單不變。
- 450格、5頁、官方整理、背包整理範圍修正全部保留。
- 新增封包靜態檢查：所有PS1禁止出現「逗號後直接關閉括號」。


v0.7.2－511種外觀名稱官方語系修正

症狀：
形狀／變體選單原本會顯示：
JXGS_cntbasketLaundryFullWhite
JXGS_cntStoreProduceBasketApples1
等遊戲內部名稱。

修正方式：
- 不人工硬寫511筆翻譯。
- DLL攔截JXGS_名稱查詢。
- 自動移除JXGS_前綴。
- 將原始官方Key交還遊戲語系系統。

範例：
JXGS_cntbasketLaundryFullWhite
→ cntbasketLaundryFullWhite
→ 遊戲官方繁體中文名稱

優點：
- 繁體中文遊戲直接顯示官方繁體名稱。
- 英文、日文、韓文、簡體中文也會跟著遊戲語言切換。
- 官方日後修正翻譯時不需要重新手動改511筆文字。
- 類別名稱與JX自訂說明仍由MOD語系提供。

F1首次查詢外觀名稱時應出現：
[JXUniversalStorage][Localization] Official alias JXGS_... -> cnt....

注意：
若某個官方方塊本身沒有官方翻譯，該單一物件仍可能顯示官方內部Key；
此時只需回報該物件名稱，不影響容量、翻頁或放置。


v0.7.3－全部511種中／日／韓／英名稱

真正修正範圍：
- 不是只翻譯九個分類。
- 不是只嘗試轉回官方Key。
- 511種JXGS官方儲存外觀，每一種都建立明確語系資料。

安裝器會讀取：
Data\Config\Localization.txt
或 Data\Config\Localization.csv

每一種外觀依序尋找：
1. 該官方方塊自己的名稱。
2. 官方LocalizationKey。
3. Extends父方塊名稱。
4. 父方塊再往上的名稱。
5. 官方完全沒有名稱時，產生不含JXGS_cnt前綴的可讀備援名稱。

安裝後產生：
Mods\JX_UniversalStorage_450_Paging\GlobalStorageLocalization.tsv

固定511筆，每筆包含：
- 英文
- 日文
- 韓文
- 簡體中文
- 繁體中文

DLL會優先讀取這511筆完整語系表。
F1應看到：
[JXUniversalStorage][Localization] Loaded explicit multilingual names=511 from GlobalStorageLocalization.tsv.

安裝畫面應看到：
完整語系名稱：511 / 511
中文／日文／韓文／英文：全部建立


v0.7.4－Windows PowerShell 5.1 字串處理修正

v0.7.3 安裝錯誤：
Verify_GlobalStorage_Sources.ps1 的 Normalize-LocalizationCell
使用了換行後繼續呼叫 .Replace()／.Trim() 的寫法。

PowerShell 7 可接受部分相近語法，但 Windows 內建的
Windows PowerShell 5.1 會回報：
- 運算式中遺失 ')'
- '(' 後面必須是運算式
- 缺少 '}'

v0.7.4 修正：
- 改用 $Text 中間變數。
- 每次 Replace() 各自形成完整陳述式。
- 最後單獨 return $Text.Trim()。
- 不再使用換行成員方法鏈。
- 保留全部511筆中／日／韓／英／簡中／繁中名稱生成。
- 保留511種外觀、9個類別、450格、5頁與整理安全機制。


v0.7.5－511種來源清單讀取路徑修正

v0.7.4 安裝錯誤：
驗證腳本從已安裝目標資料夾尋找：
Mods\JX_UniversalStorage_450_Paging\GLOBAL_STORAGE_SOURCES.txt

但驗證執行當下，這份來源清單仍位於解壓縮安裝包根目錄，
所以會顯示「找不到511種外觀來源清單」。

v0.7.5 修正：
- Verify_GlobalStorage_Sources.ps1 改從 $PSScriptRoot 讀取來源清單。
- $PSScriptRoot 就是驗證腳本所在的解壓縮安裝包資料夾。
- 安裝器另將來源清單、納入清單、排除清單與說明複製進遊戲MOD目錄。
- 不受桌面資料夾名稱、中文字元或路徑長度影響。
- 511筆中／日／韓／英／簡中／繁中名稱生成流程保留。
- 511種外觀、9類選擇器、450格、5頁與整理安全機制全部保留。

安裝成功後應存在：
Mods\JX_UniversalStorage_450_Paging\GLOBAL_STORAGE_SOURCES.txt
Mods\JX_UniversalStorage_450_Paging\GlobalStorageLocalization.tsv
Mods\JX_UniversalStorage_450_Paging\GLOBAL_STORAGE_VERIFICATION.txt


v0.7.6－全部511種圖示解析版

根據使用者提供的四段遊戲影片確認：
部分官方世界物件有模型、名稱與儲存功能，但沒有可直接使用的物品圖示；
v0.7.5 又把來源方塊名稱一律當作CustomIcon，造成部分項目顯示空白。

本版不只修影片中的單一項目，而是重新解析全部511種：

1. 官方來源名稱本身已被官方CustomIcon引用
   → 使用來源名稱圖示。

2. 子方塊沒有直接圖示，但父方塊有
   → 沿Extends取得官方圖示。

3. 同一個模型Prefab有其他官方方塊使用可用圖示
   → 使用同模型圖示。

4. 同家具系列有已驗證圖示
   → 使用同系列圖示。

5. 官方整個系列沒有專屬物品圖示
   → 使用同類別保底圖示，避免空白。

解析結果：
- 官方原名圖示：124
- 官方繼承圖示：282
- 同模型圖示：6
- 同系列圖示：52
- 類別保底：47
- 合計：511

綠色軍用儲物箱：
- 舊版錯誤圖示：cntFootlockerClosedGreen
- 官方實際圖示：cntFootlockerClosedWhite
- 本版已修正。

安裝後可查看：
Mods\JX_UniversalStorage_450_Paging\GLOBAL_STORAGE_ICON_AUDIT_圖示解析.txt

重要：
本版目標是511種全部不再出現空白圖示。
少數官方完全沒有專屬圖示的物件會使用最接近的同類別圖示；
功能、名稱、模型、450格與5頁不受影響。


v0.7.7－拆除後原物件仍可使用「形狀」

問題：
分類物品在放置前可以使用「形狀」選擇外觀。
選定並放置後，方塊會變成單獨的JXGS外觀。
舊版拆除時雖然會取得原物件，但該JXGS物件沒有形狀選單，
所以無法再次改選其他外觀。

本版採用使用者選擇的方案2：
- 不拆成鐵、木材等基礎材料。
- 不強制把回收物改成通用分類物品。
- 拆除／倒塌／收回後，仍取得原本外觀物件。
- 原物件本身新增完整「形狀」功能。
- 可以再次放置原外觀。
- 也可以從同一分類改選其他外觀。

技術：
所有511種JXGS方塊新增：
ItemTypeIcon = all_blocks
SelectAlternates = true
PlaceAltBlockValue = 該分類完整外觀清單

原有回收設定保留：
Destroy → 原JXGS物件 ×1
Fall → 原JXGS物件 ×1
CanPickup → true

分類限制：
回收後只能在原本的同類別中切換。
例如洗衣籃／垃圾桶類可互相切換該分類外觀，
不會突然切換成保險櫃或冰箱。

安裝後可查看：
GLOBAL_STORAGE_SHAPE_RECOVERY_形狀回收驗證.txt
