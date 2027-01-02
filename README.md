# HC69

一些實用的 Windows 小程式，MIT 授權開源。

## SongAnalyzer — 歌曲速度 / Key / 拍號分析

貼上歌曲連結（YouTube 等）或選擇本機音檔，分析出 BPM、調性（Key）與拍號。

- 原始碼：`song_analyzer.py`（Python + NumPy，yt-dlp 下載、ffmpeg 解碼）
- Windows exe：到 [Releases](../../releases) 下載 `SongAnalyzer.exe`，免安裝
- 推上 main 後 GitHub Actions 會自動編譯並發布新版 exe（見 `build.ps1`）

分析結果為演算法估計：BPM 可能差一倍、Key 可能混淆關係大小調、拍號主要區分 3/4 與 4/4。

## TimeChime — 整點報時

Windows 桌面報時程式：整點或半點報時、可設定報時時段、自訂報時音效（wav/mp3）、系統匣常駐、開機自啟。

- 原始碼：`time-chime/Program.cs`（C# WinForms，.NET Framework 4.8）
- 編譯：`csc /target:winexe /out:TimeChime.exe Program.cs`（需參照 System.Windows.Forms、System.Drawing）

## DeskConsole — 主控台

半透明桌面主控台（顯示層級僅高於桌面、可被任何程式擋住），快捷鍵呼叫，功能包含：

- 系統資訊（CPU / RAM 使用率，超過 80% 紅字）、網路上下行、硬碟空間、開機時間
- 音控台：主音量與各程式音量控制（WASAPI）
- 螢幕黑屏：指定螢幕，或自動避開全螢幕程式所在的螢幕
- Dock 快捷列（RocketDock 風格）：拖放加入，支援多程式群組捷徑，一鍵同時開啟多個程式
- 整點報時（整合 TimeChime）：整點/半點、時段、自訂音效
- 專注模式：黑屏其他螢幕、靜音白名單以外程式、暫停報時、隱藏 Dock、啟動指定程式、專注計時

預設快捷鍵（可自訂）：呼叫主控台 Ctrl+Alt+D、黑屏 Ctrl+Alt+B、靜音 Ctrl+Alt+M、Dock Ctrl+Alt+K、專注模式 Ctrl+Alt+F。

- 原始碼：`desk-console/Program.cs`（C# WinForms，.NET Framework 4.8）
- 詳細說明：[desk-console/README.md](desk-console/README.md)

## 授權

[MIT](LICENSE)
