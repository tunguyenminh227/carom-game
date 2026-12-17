# Build file AAB để tải lên Google Play. Đóng Unity của đúng thư mục này trước khi chạy.
#   .\scripts\build-android.ps1 -Keystore D:\noi-cat-rieng\carom-upload.jks -Alias upload
#   .\scripts\build-android.ps1 -TestSigning     # ký tạm để kiểm tra, không tải lên Play được
# Mật khẩu hỏi lúc chạy, không lưu ở đâu. Không để keystore trong repo.
param(
    [string]$Keystore,
    [string]$Alias = 'upload',
    [switch]$TestSigning,
    [string]$Output,
    [string]$Unity
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot

$version = [regex]::Match((Get-Content "$root\ProjectSettings\ProjectVersion.txt" -Raw), 'm_EditorVersion: (\S+)').Groups[1].Value
if (-not $Unity) {
    $Unity = "E:\Unity\$version\Editor\Unity.exe", "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe" |
        Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $Unity -or -not (Test-Path $Unity)) { throw "Không thấy Unity $version. Chỉ đường dẫn bằng -Unity." }

$settings = Get-Content "$root\ProjectSettings\ProjectSettings.asset" -Raw
$name = [regex]::Match($settings, '(?m)^  bundleVersion: (\S+)').Groups[1].Value
$code = [regex]::Match($settings, '(?m)^  AndroidBundleVersionCode: (\d+)').Groups[1].Value
if (-not $Output) {
    $suffix = if ($TestSigning) { '-kythu' } else { '' }
    $Output = "$root\Builds\carom-$name-$code$suffix.aab"
}

function Read-Secret([string]$prompt) {
    $secure = Read-Host $prompt -AsSecureString
    (New-Object System.Net.NetworkCredential('', $secure)).Password
}

# Unity tự ghi vào các file này khi build (đường dẫn keystore, cờ shader...). Giữ bản gốc để trả lại.
$backup = Join-Path ([IO.Path]::GetTempPath()) ("carom-build-" + [guid]::NewGuid())
$touched = 'ProjectSettings\ProjectSettings.asset', 'ProjectSettings\GraphicsSettings.asset',
    'ProjectSettings\UnityConnectSettings.asset', 'Assets\Settings\Mobile_RPAsset.asset',
    'Assets\Settings\UniversalRenderPipelineGlobalSettings.asset'
if (Test-Path "$root\Temp\UnityLockfile") {
    try { [IO.File]::Open("$root\Temp\UnityLockfile", 'Open', 'ReadWrite', 'None').Close() }
    catch { throw 'Unity đang mở project này. Lưu và đóng Unity rồi chạy lại.' }
}
New-Item -ItemType Directory $backup | Out-Null
foreach ($file in $touched) { Copy-Item "$root\$file" (Join-Path $backup (Split-Path $file -Leaf)) }

$exitCode = 1
try {
    $env:CAROM_AAB_PATH = $Output
    if ($TestSigning) {
        $env:CAROM_TEST_SIGNING = '1'
    } else {
        if (-not $Keystore -or -not (Test-Path $Keystore)) { throw 'Không thấy file keystore. Chỉ đường dẫn bằng -Keystore.' }
        $env:CAROM_KEYSTORE_PATH = (Resolve-Path $Keystore).Path
        $env:CAROM_KEY_ALIAS = $Alias
        $env:CAROM_KEYSTORE_PASS = Read-Secret 'Mật khẩu keystore'
        $env:CAROM_KEY_PASS = Read-Secret 'Mật khẩu khóa (Enter nếu giống mật khẩu keystore)'
        if (-not $env:CAROM_KEY_PASS) { $env:CAROM_KEY_PASS = $env:CAROM_KEYSTORE_PASS }
    }
    New-Item -ItemType Directory -Force (Split-Path $Output) | Out-Null
    $log = "$root\Logs\build-android.log"
    Write-Host "Đang build $name ($code), lần đầu có thể lâu. Log: $log"
    $unityArgs = '-batchmode', '-quit', '-projectPath', "`"$root`"", '-buildTarget', 'Android',
        '-executeMethod', 'AndroidReleaseBuild.Build', '-logFile', "`"$log`""
    $process = Start-Process $Unity -ArgumentList $unityArgs -PassThru
    $null = $process.Handle   # giữ handle để đọc được ExitCode
    $process.WaitForExit()
    $exitCode = $process.ExitCode
} finally {
    'CAROM_AAB_PATH', 'CAROM_TEST_SIGNING', 'CAROM_KEYSTORE_PATH', 'CAROM_KEY_ALIAS', 'CAROM_KEYSTORE_PASS', 'CAROM_KEY_PASS' |
        ForEach-Object { Remove-Item "Env:$_" -ErrorAction SilentlyContinue }
    foreach ($file in $touched) { Copy-Item (Join-Path $backup (Split-Path $file -Leaf)) "$root\$file" -Force }
    Remove-Item $backup -Recurse -Force
}
if ($exitCode -ne 0 -or -not (Test-Path $Output)) { throw "Build hỏng (mã $exitCode), xem $log" }
Write-Host "Xong: $Output"
