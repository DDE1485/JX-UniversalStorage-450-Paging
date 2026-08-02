JX Universal Storage 450 Paging v0.8.3
NEXUS INSTALLATION GUIDE — 繁體中文 / 日本語 / 한국어 / English
======================================================================

【繁體中文】

快速安裝
--------
1. 下載 ZIP 後，先將整個壓縮檔完整解壓縮。
2. 完整關閉《7 Days to Die》。
3. 雙擊「INSTALL_JX_UniversalStorage.cmd」。
4. 安裝程式會自動尋找 Steam 遊戲資料夾、移除同名舊版，並安裝完整 MOD、DLL、XML、語系與九張分類圖示。
5. 若自動搜尋失敗，請選擇「直接包含 7DaysToDie.exe」的遊戲根目錄。
6. 安裝完成後，使用停用 EAC 的方式啟動遊戲。

1. 必要條件
-----------
- Windows 10 或 Windows 11。
- Steam 電腦版《7 Days to Die》。
- 已測試遊戲版本：V3.0.1(b4)。
- 必須先完整解壓縮 ZIP，不能直接在壓縮檔視窗內執行安裝程式。
- 安裝時遊戲必須完全關閉。
- Windows 必須允許執行 CMD 與 PowerShell。
- 使用者必須擁有遊戲資料夾的刪除與寫入權限。
- 本 MOD 包含 DLL，啟動遊戲時必須停用 Easy Anti-Cheat（EAC）。

2. 可能造成安裝失敗的情況
-------------------------
- 遊戲或 7DaysToDie.exe 仍在背景執行。
- 未完整解壓縮，導致 PAYLOAD、DLL、XML 或 PNG 圖示無法找到。
- 手動選錯資料夾；選取的位置必須直接包含 7DaysToDie.exe。
- Windows 權限不足，無法刪除舊 MOD 或寫入 Steam 遊戲資料夾。
- 防毒軟體、Windows Defender、受控資料夾存取或公司安全政策阻擋 CMD／PowerShell。
- ZIP 下載不完整、損壞，或解壓縮後曾刪除／移動 PAYLOAD 內容。
- 舊 MOD 檔案正被檔案管理器、編輯器、同步軟體、備份程式或防毒軟體鎖定。
- 另一份改名後的舊版 MOD 仍存在，造成重複方塊、XML、DLL 或圖示衝突。
- 使用非 Steam 版、Linux、Steam Deck、macOS、Game Pass 或非標準遊戲資料夾結構。
- 遊戲更新到尚未測試的新版本，造成 XML 或 DLL 不相容。

安裝失敗時，請提供安裝資料夾中的：
- INSTALL_RESULT.txt
- 最新的遊戲 Log
- 遊戲版本
- MOD 資料夾畫面

3. 重要注意事項
---------------
- 玩家只需要「完整解壓縮 → 關閉遊戲 → 雙擊 INSTALL_JX_UniversalStorage.cmd」；不需要手動複製檔案或修改 XML。
- 安裝程式會刪除並取代同名的 JX_UniversalStorage_450_Paging 舊版資料夾。
- 安裝程式也會移除 %APPDATA%\7DaysToDie\Mods 中的同名重複版本，避免兩份 MOD 同時載入。
- 若你曾自行修改本 MOD，更新前請先備份，否則自訂內容會被覆蓋。
- 因為本 MOD 包含 DLL，請停用 EAC；EAC 開啟時可能無法載入 DLL。
- 多人遊戲時，主機／伺服器與所有玩家應安裝相同版本，並停用 EAC。
- 請勿與修改相同方塊名稱、儲存 UI、分頁 DLL 或相同分類入口的 MOD 混用。
- 移除 MOD 前，建議先備份存檔，並清空或收回已放置的本 MOD 儲存家具。
- MOD 已針對 V3.0.1(b4) 測試；未來遊戲更新後，請先確認相容性再使用。


【日本語】

クイックインストール
--------------------
1. ZIP をダウンロードした後、必ずすべてのファイルを展開してください。
2. 7 Days to Die を完全に終了してください。
3. 「INSTALL_JX_UniversalStorage.cmd」をダブルクリックしてください。
4. インストーラーは Steam のゲームフォルダーを自動検出し、同名の旧バージョンを削除して、MOD 本体、DLL、XML、言語ファイル、9 種類のカテゴリ用アイコンをまとめてインストールします。
5. 自動検出に失敗した場合は、7DaysToDie.exe が直接入っているゲームのルートフォルダーを選択してください。
6. インストール後は、EAC を無効にしてゲームを起動してください。

1. 必要条件
-----------
- Windows 10 または Windows 11。
- Steam PC 版 7 Days to Die。
- 動作確認済みバージョン：V3.0.1(b4)。
- ZIP 内から直接実行せず、必ず完全に展開すること。
- インストール中はゲームを完全に終了していること。
- CMD と PowerShell の実行が Windows で許可されていること。
- ゲームフォルダーに対する削除・書き込み権限があること。
- この MOD は DLL を含むため、Easy Anti-Cheat（EAC）を無効にして起動すること。

2. インストールに失敗する可能性がある状況
---------------------------------------
- ゲームまたは 7DaysToDie.exe がバックグラウンドで実行中。
- ZIP が完全に展開されておらず、PAYLOAD、DLL、XML、PNG が見つからない。
- 手動選択したフォルダーが間違っている。選択先には 7DaysToDie.exe が直接存在する必要があります。
- 権限不足により、旧 MOD の削除または Steam ゲームフォルダーへの書き込みができない。
- ウイルス対策ソフト、Windows Defender、コントロールされたフォルダーアクセス、組織のセキュリティポリシーが CMD／PowerShell をブロックしている。
- ZIP のダウンロードが不完全、破損、または展開後に PAYLOAD 内のファイルを移動・削除した。
- エクスプローラー、エディター、同期ソフト、バックアップソフト、ウイルス対策ソフトが旧 MOD ファイルを使用中。
- 名前を変更した旧バージョンが残っており、ブロック、XML、DLL、アイコンが競合している。
- Steam 版 Windows 以外、Linux、Steam Deck、macOS、Game Pass、特殊なフォルダー構成を使用している。
- 未検証の新しいゲームバージョンに更新され、XML または DLL が互換性を失った。

失敗した場合は、以下を報告してください：
- INSTALL_RESULT.txt
- 最新のゲームログ
- ゲームバージョン
- MOD フォルダーのスクリーンショット

3. 注意事項
-----------
- 必要な操作は「完全展開 → ゲーム終了 → INSTALL_JX_UniversalStorage.cmd をダブルクリック」だけです。手動コピーや XML 編集は不要です。
- インストーラーは同名の JX_UniversalStorage_450_Paging フォルダーを削除して置き換えます。
- 重複読み込みを防ぐため、%APPDATA%\7DaysToDie\Mods 内の同名 MOD も削除します。
- MOD を自分で編集している場合は、更新前に必ずバックアップしてください。
- DLL を含むため EAC を無効にしてください。EAC が有効な場合、DLL が読み込まれない可能性があります。
- マルチプレイでは、ホスト／サーバーと全クライアントに同じバージョンを導入し、EAC を無効にしてください。
- 同じブロック名、ストレージ UI、ページング DLL、カテゴリ入口を変更する他の MOD と併用しないでください。
- MOD を削除する前にセーブデータをバックアップし、設置済みの MOD 収納家具を空にして回収することを推奨します。
- V3.0.1(b4) で確認済みです。ゲーム更新後は互換性を確認してください。


【한국어】

빠른 설치
---------
1. ZIP 파일을 다운로드한 뒤 전체 내용을 완전히 압축 해제하십시오.
2. 7 Days to Die를 완전히 종료하십시오.
3. 「INSTALL_JX_UniversalStorage.cmd」를 두 번 클릭하십시오.
4. 설치 프로그램이 Steam 게임 폴더를 자동으로 찾고, 같은 이름의 이전 버전을 삭제한 뒤 MOD 본체, DLL, XML, 언어 파일 및 9개의 분류 아이콘을 함께 설치합니다.
5. 자동 탐지에 실패하면 7DaysToDie.exe가 바로 들어 있는 게임 루트 폴더를 선택하십시오.
6. 설치 후 EAC를 비활성화한 상태로 게임을 실행하십시오.

1. 필수 조건
------------
- Windows 10 또는 Windows 11.
- Steam PC 버전 7 Days to Die.
- 테스트 완료 게임 버전: V3.0.1(b4).
- ZIP 내부에서 직접 실행하지 말고 반드시 전체 압축을 해제해야 합니다.
- 설치 중에는 게임이 완전히 종료되어 있어야 합니다.
- Windows에서 CMD 및 PowerShell 실행이 허용되어 있어야 합니다.
- 게임 폴더에 대한 삭제 및 쓰기 권한이 필요합니다.
- 이 MOD에는 DLL이 포함되어 있으므로 Easy Anti-Cheat(EAC)를 비활성화해야 합니다.

2. 설치가 실패할 수 있는 상황
----------------------------
- 게임 또는 7DaysToDie.exe가 백그라운드에서 실행 중인 경우.
- 압축을 완전히 해제하지 않아 PAYLOAD, DLL, XML 또는 PNG 아이콘을 찾지 못하는 경우.
- 잘못된 폴더를 선택한 경우. 선택한 폴더 안에 7DaysToDie.exe가 직접 있어야 합니다.
- 권한 부족으로 이전 MOD를 삭제하거나 Steam 게임 폴더에 쓸 수 없는 경우.
- 백신 프로그램, Windows Defender, 제어된 폴더 액세스 또는 회사 보안 정책이 CMD／PowerShell을 차단하는 경우.
- ZIP 다운로드가 불완전하거나 손상되었거나, 압축 해제 후 PAYLOAD 내용을 이동／삭제한 경우.
- 파일 탐색기, 편집기, 동기화 프로그램, 백업 프로그램 또는 백신이 이전 MOD 파일을 잠근 경우.
- 이름을 바꾼 이전 버전이 남아 블록, XML, DLL 또는 아이콘 충돌이 발생한 경우.
- Steam Windows 버전이 아닌 Linux, Steam Deck, macOS, Game Pass 또는 비표준 폴더 구조를 사용하는 경우.
- 게임이 아직 검증되지 않은 새 버전으로 업데이트되어 XML 또는 DLL 호환성이 깨진 경우.

실패 시 다음 자료를 제공하십시오:
- INSTALL_RESULT.txt
- 최신 게임 로그
- 게임 버전
- MOD 폴더 스크린샷

3. 주의사항
-----------
- 필요한 작업은 “전체 압축 해제 → 게임 종료 → INSTALL_JX_UniversalStorage.cmd 두 번 클릭”뿐입니다. 수동 복사나 XML 편집은 필요하지 않습니다.
- 설치 프로그램은 같은 이름의 JX_UniversalStorage_450_Paging 이전 폴더를 삭제하고 교체합니다.
- 중복 로드를 방지하기 위해 %APPDATA%\7DaysToDie\Mods 안의 같은 이름 MOD도 제거합니다.
- MOD를 직접 수정한 경우 업데이트 전에 반드시 백업하십시오.
- DLL이 포함되어 있으므로 EAC를 비활성화해야 합니다. EAC가 켜져 있으면 DLL이 로드되지 않을 수 있습니다.
- 멀티플레이에서는 호스트／서버와 모든 클라이언트에 같은 버전을 설치하고 EAC를 비활성화하십시오.
- 동일한 블록 이름, 저장 UI, 페이징 DLL 또는 분류 진입 항목을 변경하는 다른 MOD와 함께 사용하지 마십시오.
- MOD 제거 전 세이브 파일을 백업하고, 설치된 MOD 저장 가구를 비우거나 회수하는 것을 권장합니다.
- V3.0.1(b4)에서 테스트되었습니다. 게임 업데이트 후에는 호환성을 먼저 확인하십시오.


【English】

Quick Installation
------------------
1. Download the ZIP and fully extract all files.
2. Fully close 7 Days to Die.
3. Double-click “INSTALL_JX_UniversalStorage.cmd”.
4. The installer automatically detects the Steam game folder, removes the previous folder with the same MOD name, and installs the complete MOD, DLL, XML files, localization files, and all nine category icons.
5. If automatic detection fails, select the game root folder that directly contains 7DaysToDie.exe.
6. After installation, launch the game with EAC disabled.

1. Requirements
---------------
- Windows 10 or Windows 11.
- The Steam PC version of 7 Days to Die.
- Tested game version: V3.0.1(b4).
- The ZIP must be fully extracted. Do not run the installer from inside the archive.
- The game must be completely closed during installation.
- Windows must allow CMD and PowerShell scripts to run.
- The user must have delete and write permission for the game folder.
- This MOD contains a DLL, so Easy Anti-Cheat (EAC) must be disabled.

2. Possible Installation Failures
---------------------------------
- The game or 7DaysToDie.exe is still running in the background.
- The ZIP was not fully extracted, so PAYLOAD, DLL, XML, or PNG files cannot be found.
- The wrong folder was selected. The selected folder must directly contain 7DaysToDie.exe.
- Windows permissions prevent the installer from deleting the old MOD or writing to the Steam game folder.
- Antivirus software, Windows Defender, Controlled Folder Access, or an organization security policy blocks CMD or PowerShell.
- The ZIP download is incomplete or damaged, or files inside PAYLOAD were moved or deleted after extraction.
- File Explorer, an editor, synchronization software, backup software, or antivirus software is locking the old MOD files.
- A renamed copy of an older version is still installed and causes duplicate block, XML, DLL, or icon conflicts.
- The user is running a non-Steam build, Linux, Steam Deck, macOS, Game Pass, or a non-standard game-folder structure.
- The game has been updated to an untested version and the XML or DLL is no longer compatible.

When reporting an installation failure, please include:
- INSTALL_RESULT.txt
- The latest game log
- Your game version
- A screenshot of the MOD folder

3. Important Notes
------------------
- The only required steps are: fully extract the ZIP, close the game, and double-click INSTALL_JX_UniversalStorage.cmd. No manual file copying or XML editing is required.
- The installer deletes and replaces the existing JX_UniversalStorage_450_Paging folder with the same name.
- The installer also removes a duplicate copy with the same name from %APPDATA%\7DaysToDie\Mods to prevent the game from loading two copies.
- Back up the MOD before updating if you have made personal edits, because the installer will overwrite them.
- Disable EAC because this MOD contains a DLL. With EAC enabled, the DLL may not load.
- For multiplayer, the host/server and every client should install the same MOD version and disable EAC.
- Do not combine this MOD with another MOD that changes the same block names, storage UI, paging DLL, or category selector entries.
- Before uninstalling, back up your save and preferably empty or pick up all storage furniture added by this MOD.
- This release was tested on V3.0.1(b4). Check compatibility before using it after a future game update.
