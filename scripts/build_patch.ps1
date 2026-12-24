#requires -Version 5.1
<#
  Dokuro 汉化 + 键位 + 1080p 补丁 —— 从你自己的正版游戏副本重新生成并安装。
  用法:  powershell -ExecutionPolicy Bypass -File scripts\build_patch.ps1 -GameDir "<Dokuro 安装目录>"
         可加 -NoInstall 只生成到 _mod\patched，之后可自行运行 _mod\安装汉化补丁.bat
  要求:  Windows + .NET Framework 4.x (csc) + Python 3 (.NET/Pillow/numpy) + 系统自带微软雅黑 (msyh.ttc)
#>
param(
    [string]$GameDir = "",
    [switch]$NoInstall
)
$ErrorActionPreference = 'Stop'
$Repo = Split-Path -Parent $PSScriptRoot

if (-not $GameDir) {
    # 默认猜测：仓库在 <游戏目录>\_mod\repo\<仓库名>
    $cand = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $Repo))
    if ($cand -and (Test-Path (Join-Path $cand 'main.exe'))) { $GameDir = $cand }
}
if (-not $GameDir -or -not (Test-Path (Join-Path $GameDir 'main.exe'))) {
    Write-Host "用法: build_patch.ps1 -GameDir `"<Dokuro 安装目录>`" [-NoInstall]" -ForegroundColor Yellow
    exit 1
}
$GameDir = (Resolve-Path $GameDir).Path
$Managed = Join-Path $GameDir 'main_Data\Managed'
$OrigDll = Join-Path $Managed 'Assembly-CSharp.dll'
$OrigAsset = Join-Path $GameDir 'main_Data\sharedassets0.assets'
$OrigMainData = Join-Path $GameDir 'main_Data\mainData'
$Mod = Join-Path $GameDir '_mod'
$Backup = Join-Path $Mod 'backup_original'
$Patched = Join-Path $Mod 'patched'
$Work = Join-Path $Repo 'build'
$WorkAsm = Join-Path $Work 'workasm'
$Bin = Join-Path $Work 'bin'
$Src = Join-Path $Repo 'src'
$Cecil = Join-Path $Src 'lib\Mono.Cecil.dll'

function Fail($msg) { Write-Host "[FAILED] $msg" -ForegroundColor Red; exit 1 }
function Step($msg) { Write-Host "`n=== $msg ===" -ForegroundColor Cyan }

# ---- 0. 检查环境 ----
$csc40 = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc40)) { $csc40 = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc40)) { Fail '找不到 .NET Framework 4.x 的 csc.exe' }
$csc35 = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v3.5\csc.exe'
if (-not (Test-Path $csc35)) { $csc35 = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v3.5\csc.exe' }
if (-not (Test-Path $csc35)) { $csc35 = $csc40 }
$python = Get-Command python -ErrorAction SilentlyContinue
if (-not $python) { Fail '找不到 python，请先安装 Python 3 并勾选 Add to PATH' }
& $python.Source -c "import PIL, numpy" 2>$null
if ($LASTEXITCODE -ne 0) { Fail '缺少 Pillow / numpy，请执行: python -m pip install pillow numpy' }

# ---- 1. 校验原始文件（必须是未打过补丁的副本） ----
$ORIG_SIZES = @{ $OrigDll = 932864; $OrigAsset = 4993856; $OrigMainData = 24352 }
foreach ($k in $ORIG_SIZES.Keys) {
    if (-not (Test-Path $k)) { Fail "文件缺失: $k" }
    $len = (Get-Item $k).Length
    if ($len -ne $ORIG_SIZES[$k]) {
        Fail ("{0} 大小 {1} 不等于原版 {2}：看起来已经打过补丁。`n请先运行 _mod\恢复原版.bat 还原后再构建。" -f $k, $len, $ORIG_SIZES[$k])
    }
}
New-Item -ItemType Directory -Force -Path $Backup, $Patched, $Bin, $WorkAsm | Out-Null
# 把游戏自带的所有托管程序集复制到工作目录，Cecil 写回时需要解析引用
Get-ChildItem (Join-Path $Managed '*.dll') | Where-Object { $_.Name -ne 'DokuroKeys.dll' } | Copy-Item -Destination $WorkAsm -Force

# ---- 2. 备份原始文件 ----
Step '备份原版文件到 _mod\backup_original'
Copy-Item $OrigDll (Join-Path $Backup 'Assembly-CSharp.dll.bak') -Force
Copy-Item $OrigMainData (Join-Path $Backup 'mainData.bak') -Force
Copy-Item $OrigAsset (Join-Path $Backup 'sharedassets0.assets.bak') -Force

# ---- 3. 编译工具（C# 4.0） ----
Step '编译补丁工具'
$toolDefs = @(
    @{ name = 'PatchKeys';      src = 'PatchKeys.cs';      cecil = $false },
    @{ name = 'PatchResolution'; src = 'PatchResolution.cs'; cecil = $true  },
    @{ name = 'PatchText';      src = 'PatchText.cs';      cecil = $true  },
    @{ name = 'InjectKeysUI';   src = 'InjectKeysUI.cs';   cecil = $true  }
)
foreach ($t in $toolDefs) {
    $refs = @()
    if ($t.cecil) { $refs += "/r:$Cecil" }
    $args = @('/nologo', '/optimize+', "/out:$Bin\$($t.name).exe", "$Src\$($t.src)") + $refs
    & $csc40 @args
    if ($LASTEXITCODE -ne 0) { Fail "编译 $($t.name) 失败" }
}

Copy-Item $Cecil $Bin -Force   # 运行期需要 Mono.Cecil.dll 与工具同目录

# ---- 4. 文本 + 分辨率补丁（输入：原版 DLL 的副本） ----
Step '应用 1080p 与中文文本补丁'
$s1 = Join-Path $WorkAsm 'step1_resolution.dll'
$s2 = Join-Path $WorkAsm 'step2_chinese.dll'
$final = Join-Path $WorkAsm 'Assembly-CSharp.patched.dll'
Copy-Item $OrigDll $s1 -Force
& "$Bin\PatchResolution.exe" $s1 1920 1080
if ($LASTEXITCODE -ne 0) { Fail 'PatchResolution 失败' }
& "$Bin\PatchText.exe" $s1 $s2 (Join-Path $Repo 'translations\translation_zh.tsv')
if ($LASTEXITCODE -ne 0) { Fail 'PatchText 失败' }

# ---- 5. 编译 DokuroKeys.dll（.NET 3.5，针对 Unity 自带程序集） ----
Step '编译 DokuroKeys.dll'
$args = @('/nologo', '/target:library', '/nostdlib+', "/out:$Bin\DokuroKeys.dll",
    "/r:$Managed\mscorlib.dll", "/r:$Managed\System.dll", "/r:$Managed\System.Core.dll", "/r:$Managed\UnityEngine.dll",
    "$Src\DokuroKeys\DokuroKeys.cs")
& $csc35 @args
if ($LASTEXITCODE -ne 0 -or -not (Test-Path "$Bin\DokuroKeys.dll")) { Fail '编译 DokuroKeys.dll 失败' }

# ---- 6. 注入键位界面 ----
Step '注入键位设置界面'
& "$Bin\InjectKeysUI.exe" $s2 "$Bin\DokuroKeys.dll" $final
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $final)) { Fail 'InjectKeysUI 失败' }

# ---- 7. 键位补丁（mainData 副本） ----
Step '应用键位补丁'
$md = Join-Path $Work 'mainData'
Copy-Item $OrigMainData $md -Force
& "$Bin\PatchKeys.exe" $md
if ($LASTEXITCODE -ne 0) { Fail 'PatchKeys 失败' }

# ---- 8. 字体重建（含 1024² 图集与额外 UI 字形） ----
Step '重建中文字体资源'
& $python.Source (Join-Path $Repo 'tools\build_font.py') $GameDir
if ($LASTEXITCODE -ne 0) { Fail 'build_font.py 失败' }
$assetOut = Join-Path $Mod 'font_probe\sharedassets0.new'
if (-not (Test-Path $assetOut)) { Fail '未生成 sharedassets0.new' }

# ---- 9. 汇集补丁文件 ----
Step '汇集到 _mod\patched'
Copy-Item $final (Join-Path $Patched 'Assembly-CSharp.dll') -Force
Copy-Item "$Bin\DokuroKeys.dll" (Join-Path $Patched 'DokuroKeys.dll') -Force
Copy-Item $md (Join-Path $Patched 'mainData') -Force
Copy-Item $assetOut (Join-Path $Patched 'sharedassets0.assets') -Force
Copy-Item (Join-Path $Repo 'scripts\安装汉化补丁.bat') (Join-Path $Mod '安装汉化补丁.bat') -Force
Copy-Item (Join-Path $Repo 'scripts\恢复原版.bat') (Join-Path $Mod '恢复原版.bat') -Force

$expected = @{
    (Join-Path $Patched 'Assembly-CSharp.dll')  = 889856
    (Join-Path $Patched 'DokuroKeys.dll')       = 14848
    (Join-Path $Patched 'mainData')             = 24352
    (Join-Path $Patched 'sharedassets0.assets') = 5800528
}
foreach ($k in $expected.Keys) {
    $len = (Get-Item $k).Length
    if ($len -ne $expected[$k]) { Write-Host ("[WARN] 大小与参考构建不同: {0} = {1} (参考 {2})" -f (Split-Path $k -Leaf), $len, $expected[$k]) -ForegroundColor Yellow }
}
Get-ChildItem $Patched -File | ForEach-Object { "  {0}  {1}" -f $_.Length, $_.Name }

# ---- 10. 安装到游戏目录 ----
if (-not $NoInstall) {
    Step '安装到游戏目录'
    Copy-Item (Join-Path $Patched 'Assembly-CSharp.dll') (Join-Path $Managed 'Assembly-CSharp.dll') -Force
    Copy-Item (Join-Path $Patched 'DokuroKeys.dll') (Join-Path $Managed 'DokuroKeys.dll') -Force
    Copy-Item (Join-Path $Patched 'mainData') (Join-Path $GameDir 'main_Data\mainData') -Force
    Copy-Item (Join-Path $Patched 'sharedassets0.assets') (Join-Path $GameDir 'main_Data\sharedassets0.assets') -Force
    Write-Host '已安装。运行 main.exe 开始游戏。' -ForegroundColor Green
} else {
    Write-Host '未安装（-NoInstall）。可运行 _mod\安装汉化补丁.bat 安装。' -ForegroundColor Yellow
}
Write-Host ("`n完成。哈希：" ) 
Get-ChildItem $Patched -File | ForEach-Object { "  {0}  {1}" -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash, $_.Name }
