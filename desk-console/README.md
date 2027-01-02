# DeskConsole — 主控台

Windows 桌面主控台（C# WinForms，.NET Framework 4.8，單一檔案 `Program.cs`）。
半透明視窗，顯示層級僅高於桌面、可被任何程式擋住（非最上層），用快捷鍵呼叫。

## 功能

- **系統資訊**：時鐘、CPU / RAM 使用率（超過 80% 紅字粗體）、網路上下行速度、系統碟剩餘空間、開機時間，每秒更新。
- **音控台**：主音量與各程式音量滑桿、靜音（WASAPI），自動重新整理。
- **螢幕黑屏**：指定螢幕，或自動避開正在全螢幕的螢幕、黑掉另一台；Esc / 快捷鍵 / 雙擊離開。
- **Dock 快捷列**（RocketDock 風格）：螢幕左/右側半透明圖示列，拖放程式加入、點一下啟動、右鍵編輯/移除。
  - **多程式捷徑**：一次拖入多個檔案會組成一個群組捷徑，點一下同時開啟全部程式；右鍵「編輯」可改名、增減程式清單。
- **整點報時**（整合 TimeChime）：整點或整點+半點、可設定時段（含跨夜）或全天、內建雙音鈴聲或自訂音效（wav/mp3/wma/m4a）、試聽與音量。
- **專注模式**：一鍵切換，可設定：黑屏其他螢幕、靜音白名單以外的程式（結束自動還原）、暫停報時、隱藏 Dock、開始時啟動指定程式、專注計時（時間到鈴聲＋系統匣通知，可自動結束）。
- **手機 App 風介面**：深色卡片版面，底部四分頁（主控台 / 音控台 / 專注 / 設定）。
- **小資訊塊**：按視窗右上角 X 會縮成桌面上的小型長方資訊塊（時鐘、CPU/RAM、專注狀態、下次報時），半透明、僅高於桌面、可拖曳並記住位置；雙擊或呼叫快捷鍵還原主控台，右鍵選單可設定/黑屏/專注/結束。
- 系統匣常駐、開機自動啟動（系統匣選單）、單一執行個體；結束程式請用系統匣或小資訊塊右鍵選單的「結束」。

## 預設快捷鍵（皆可在設定中自訂）

| 功能 | 快捷鍵 |
| --- | --- |
| 呼叫/隱藏主控台 | Ctrl+Alt+D |
| 黑屏切換 | Ctrl+Alt+B |
| 主音量靜音 | Ctrl+Alt+M |
| Dock 開關 | Ctrl+Alt+K |
| 專注模式 | Ctrl+Alt+F |

設定保存在 `%AppData%\DeskConsole\settings.txt`。

## 編譯

Windows（.NET Framework csc）：

```
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /win32icon:DeskConsole.ico /out:DeskConsole.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll Program.cs
```

授權：MIT（見 repo 根目錄 LICENSE，Copyright (c) 2026 HC69）
