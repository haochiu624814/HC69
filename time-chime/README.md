# TimeChime — 整點報時

Windows 桌面報時程式（C# WinForms，.NET Framework 4.8，單一檔案 `Program.cs`）。

功能：
- 整點報時，或整點＋半點
- 可設定報時時段（含跨夜時段）或全天
- 內建柔和雙音鐘聲，或自訂音效檔（wav/mp3/wma/m4a），可試聽與調整音量
- 設定自動保存於 `%AppData%\TimeChime\settings.txt`
- 關閉視窗縮到系統匣、系統匣選單、可選開機自啟、單一執行個體

編譯（Windows，.NET Framework csc）：

```
csc /target:winexe /out:TimeChime.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll Program.cs
```

授權：MIT（見 repo 根目錄 LICENSE）
