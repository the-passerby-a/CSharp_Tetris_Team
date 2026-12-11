# 俄罗斯方块演示存档切换脚本
# 用法（先关闭游戏窗口）：
#   powershell -ExecutionPolicy Bypass -File .\报告写作文档\演示存档\切换演示存档.ps1 -Profile 正常
#   -Profile: 正常 / 破纪录 / 空 / 恢复
#   -Target : publish（默认，发布版） / debug（Visual Studio F5 调试版）
param(
    [ValidateSet('正常','破纪录','空','恢复')]
    [string]$Profile = '正常',
    [ValidateSet('publish','debug')]
    [string]$Target = 'publish'
)

$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$repo = Split-Path -Parent (Split-Path -Parent $here)

if (Get-Process -Name 'Tetris.Wpf' -ErrorAction SilentlyContinue) {
    Write-Host '检测到游戏正在运行，请先关闭游戏窗口再切换存档。' -ForegroundColor Yellow
    exit 1
}

switch ($Target) {
    'publish' { $targetRoot = Join-Path $repo 'publish' }
    'debug'   { $targetRoot = Join-Path $repo 'src\Tetris.Wpf\bin\Debug\net10.0-windows' }
}
if (-not (Test-Path $targetRoot)) {
    Write-Host "目标目录不存在：$targetRoot" -ForegroundColor Red
    Write-Host '请先编译或发布程序（publish 目录 / Visual Studio 生成 Debug 版本）。'
    exit 1
}
$targetSave = Join-Path $targetRoot 'Save'
$backupRoot = Join-Path $here '原始存档备份'
$backup = Join-Path $backupRoot $Target

function Backup-CurrentSave {
    if ((Test-Path $targetSave) -and (-not (Test-Path $backup))) {
        New-Item -ItemType Directory -Force -Path $backupRoot | Out-Null
        Copy-Item $targetSave $backup -Recurse -Force
        Write-Host "已备份原有存档：$backup"
    }
}

if ($Profile -eq '恢复') {
    if (-not (Test-Path $backup)) {
        Write-Host "没有找到原始存档备份（$backup），无法恢复。可用 -Profile 正常 重新装入演示存档。" -ForegroundColor Red
        exit 1
    }
    if (Test-Path $targetSave) { Remove-Item $targetSave -Recurse -Force }
    Copy-Item $backup $targetSave -Recurse -Force
    Write-Host '已恢复为切换前的原始存档。'
}
elseif ($Profile -eq '空') {
    Backup-CurrentSave
    if (Test-Path $targetSave) { Remove-Item $targetSave -Recurse -Force }
    Write-Host '已删除存档（模拟“首次安装 / 存档缺失”）。'
    Write-Host '预期：启动正常，BEST 显示 —；打开排行榜显示“还没有成绩。完成一局游戏后即可上榜。”'
}
else {
    Backup-CurrentSave
    $source = if ($Profile -eq '正常') { Join-Path $here '1-完整数据\Save' } else { Join-Path $here '2-破纪录演示\Save' }
    if (-not (Test-Path $source)) {
        Write-Host "演示存档不存在：$source" -ForegroundColor Red
        exit 1
    }
    if (Test-Path $targetSave) { Remove-Item $targetSave -Recurse -Force }
    Copy-Item $source $targetSave -Recurse -Force
    if ($Profile -eq '正常') {
        Write-Host '已切换到【完整数据】演示存档。'
        Write-Host '预期：启动后 BEST 显示 514（十六进制，等于十进制 1300）；历史排行榜 7 条记录，' +
                    '分数依次为 514、320、1F4、12C、C8、64、0。'
    }
    else {
        Write-Host '已切换到【破纪录演示】演示存档。'
        Write-Host '预期：启动后 BEST 显示 —；历史排行榜 2 条 0 分记录。'
        Write-Host '消掉 1 行（100 分）并结束一局后，BEST 变为 64，重启程序后仍然是 64。'
    }
}
Write-Host ("目标位置：" + $targetSave)
