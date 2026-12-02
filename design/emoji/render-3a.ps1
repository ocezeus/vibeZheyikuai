# 渲染 3A 外置气泡三种挂法（1280×720，干净截图）
# 用法：powershell -ExecutionPolicy Bypass -File .\render-3a.ps1
$ErrorActionPreference = 'Stop'
$chrome = 'C:\Program Files\Google\Chrome\Application\chrome.exe'
if (-not (Test-Path $chrome)) { $chrome = 'C:\Program Files (x86)\Google\Chrome\Application\chrome.exe' }
if (-not (Test-Path $chrome)) { throw '找不到 Chrome，没法出图' }

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$shots = Join-Path $root 'shots'
New-Item -ItemType Directory -Force -Path $shots | Out-Null
$page = 'file:///' + ((Join-Path $root 'bubble-3a.html') -replace '\\', '/')

foreach ($k in @('1','2','3')) {
    $out = Join-Path $shots ("3a-{0}.png" -f $k)
    $url = "$page?only=$k&clean=1"
    $eap = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    & $chrome --headless=new --disable-gpu --hide-scrollbars --force-device-scale-factor=1 `
        --window-size=1280,720 --virtual-time-budget=1600 --user-data-dir="$env:TEMP\wc-3a-$k" `
        --screenshot="$out" $url 2>$null | Out-Null
    $ErrorActionPreference = $eap
    if (-not (Test-Path $out)) { throw "出图失败：$out" }
    Write-Host ("ok  shots/3a-{0}.png" -f $k)
}
Write-Host "全部输出在：$shots"
