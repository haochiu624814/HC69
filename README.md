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

## 授權

[MIT](LICENSE)
