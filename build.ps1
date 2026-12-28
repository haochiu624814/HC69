$ErrorActionPreference = 'Stop'
pip install pyinstaller numpy yt-dlp
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$ff = Get-Command ffmpeg -ErrorAction SilentlyContinue
if ($ff) {
    Write-Host "Using preinstalled ffmpeg: $($ff.Source)"
    Copy-Item $ff.Source .\ffmpeg.exe -Force
} else {
    Write-Host "Downloading ffmpeg..."
    curl.exe -L --retry 3 --fail -o ffmpeg.zip "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    Expand-Archive ffmpeg.zip -DestinationPath ffmpeg_pkg -Force
    $exe = Get-ChildItem -Recurse ffmpeg_pkg -Filter ffmpeg.exe | Select-Object -First 1
    if (-not $exe) { throw "ffmpeg.exe not found in archive" }
    Copy-Item $exe.FullName .\ffmpeg.exe -Force
}
.\ffmpeg.exe -version | Select-Object -First 1

pyinstaller --onefile --windowed --name SongAnalyzer --add-binary "ffmpeg.exe;." song_analyzer.py
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Get-Item dist\SongAnalyzer.exe | Select-Object Name, Length
