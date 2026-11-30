# 上班工具箱 · 绢本设计稿出图：index.html → shots\
#   .\render.ps1                     # 7 套整页（1560×2460）
#   .\render.ps1 -Stage              # 7 套桌面场景（1500×900）
#   .\render.ps1 -Theme zhusha -Stage -Scale 1.6
param(
    [string[]]$Theme = @('zhusha', 'qingjin', 'shiliu', 'kongque', 'zitan', 'hupo', 'baoxiang'),
    [switch]$Stage,
    [double]$Scale = 1,
    [int]$Width = 1560,
    [int]$Height = 2460,
    [string]$Out = 'shots'
)
$ErrorActionPreference = 'Stop'
$chrome = 'C:\Program Files\Google\Chrome\Application\chrome.exe'
if (-not (Test-Path $chrome)) { throw "找不到 Chrome：$chrome" }
$html = Join-Path $PSScriptRoot 'index.html'
if (-not (Test-Path $html)) { throw "找不到 $html" }
$outDir = if ([System.IO.Path]::IsPathRooted($Out)) { $Out } else { Join-Path $PSScriptRoot $Out }
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$w = if ($Stage) { 1500 } else { $Width }
$h = if ($Stage) { 900 } else { $Height }
$suffix = if ($Stage) { '?only=stage' } else { '' }

foreach ($t in $Theme) {
    $ud = Join-Path $env:TEMP ('wc-silk-' + [guid]::NewGuid().ToString('N'))
    $name = if ($Stage) { "stage-$t.png" } else { "full-$t.png" }
    $png = Join-Path $outDir $name
    $url = 'file:///' + ($html -replace '\\', '/') + $suffix + '#' + $t
    $args = @(
        '--headless=new', '--disable-gpu', '--hide-scrollbars',
        "--force-device-scale-factor=$Scale",
        "--window-size=$w,$h",
        '--virtual-time-budget=4500',
        "--user-data-dir=$ud",
        "--screenshot=$png",
        $url
    )
    $p = Start-Process -FilePath $chrome -ArgumentList $args -Wait -PassThru -NoNewWindow
    if ($p.ExitCode -ne 0 -or -not (Test-Path $png)) { throw "Chrome 出图失败：$t（exit $($p.ExitCode)）" }
    Remove-Item $ud -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host ("{0}  {1:N0} KB" -f $name, ((Get-Item $png).Length / 1KB))
}
