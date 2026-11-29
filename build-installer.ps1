# Tạo file cài SnippingTool_vNN.exe.
#
# Muốn phát hành bản mới:
#   1. Tăng <ReleaseNumber> trong SnippingTool.csproj lên 1.
#   2. Chạy lại file này. File cài nằm trong thư mục Installer, cạnh thư mục mã nguồn.
param(
    [string]$OutputDir = (Join-Path (Split-Path $PSScriptRoot) 'Installer'),
    # Thư mục tạm cần đường dẫn ngắn, vì Inno Setup không mở được file có đường dẫn từ 260 ký tự.
    [string]$WorkDir = (Join-Path $env:LOCALAPPDATA 'SnippingToolBuild'),
    [int]$ReleaseNumber = 0,  # Chỉ dùng khi chạy thử. Bình thường số này lấy từ SnippingTool.csproj.
    [switch]$KeepWorkDir      # Giữ lại thư mục tạm, trong đó có bản app chạy được mà không cần cài.
)
$ErrorActionPreference = 'Stop'

# Đổi sang đường dẫn đầy đủ, vì PowerShell và Inno Setup hiểu đường dẫn tương đối khác nhau.
$OutputDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDir)
$WorkDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($WorkDir)

$project = Join-Path $PSScriptRoot 'SnippingTool.csproj'
$script = Join-Path $PSScriptRoot 'installer\SnippingTool.iss'
$appDir = Join-Path $WorkDir 'app'

$iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") |
    Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Chưa có Inno Setup 6. Hãy cài từ https://jrsoftware.org/isdl.php rồi chạy lại.' }

# 1. Tạo app.
if (Test-Path -LiteralPath $appDir) { Remove-Item -LiteralPath $appDir -Recurse -Force }
$publish = @('publish', $project, '-c', 'Release', '-o', $appDir, '-v', 'quiet', '--nologo', '-p:DebugType=none')
if ($ReleaseNumber -gt 0) { $publish += "-p:ReleaseNumber=$ReleaseNumber" }
& dotnet @publish
if ($LASTEXITCODE -ne 0) { throw 'Không tạo được app.' }

# App chỉ chạy trên Windows 64-bit nên không cần thư viện 32-bit.
$x86 = Join-Path $appDir 'x86'
if (Test-Path -LiteralPath $x86) { Remove-Item -LiteralPath $x86 -Recurse -Force }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'THIRD-PARTY-NOTICES.txt') -Destination $appDir

# 2. Chép .NET vào cạnh app, để máy người dùng không cần cài .NET.
$dotnetRoot = Split-Path (Get-Command dotnet).Source
$parts = 'host\fxr', 'shared\Microsoft.NETCore.App', 'shared\Microsoft.WindowsDesktop.App'
$runtime = Get-ChildItem -LiteralPath (Join-Path $dotnetRoot $parts[2]) -Directory |
    Where-Object { $_.Name -match '^10\.0\.\d+$' } |
    Sort-Object { [version]$_.Name } -Descending |
    Where-Object { $v = $_.Name; @($parts | Where-Object { -not (Test-Path -LiteralPath (Join-Path $dotnetRoot "$_\$v")) }).Count -eq 0 } |
    Select-Object -First 1 -ExpandProperty Name
if (-not $runtime) { throw 'Không tìm thấy .NET 10 Desktop Runtime trên máy này.' }
foreach ($part in $parts) {
    $target = Join-Path $appDir "dotnet\$part"
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item -LiteralPath (Join-Path $dotnetRoot "$part\$runtime") -Destination $target -Recurse
}
foreach ($file in 'LICENSE.txt', 'ThirdPartyNotices.txt') {
    Copy-Item -LiteralPath (Join-Path $dotnetRoot $file) -Destination (Join-Path $appDir 'dotnet')
}

# 3. Đóng gói thành một file cài.
New-Item -ItemType Directory -Force $OutputDir | Out-Null
$base = (Get-Item -LiteralPath $appDir).FullName
$longest = (Get-ChildItem -LiteralPath $base -Recurse -File |
    ForEach-Object { $_.FullName.Length - $base.Length - 1 } | Measure-Object -Maximum).Maximum
if ($base.Length + 1 + $longest -gt 259) {
    throw "Đường dẫn của thư mục tạm quá dài: $base. Hãy chọn thư mục ngắn hơn, ví dụ: -WorkDir C:\SnippingToolBuild"
}
& $iscc /Qp "/DAppDir=$appDir" "/DOutputDir=$OutputDir" "/DRuntimeVersion=$runtime" "/DLongestFile=$longest" $script
if ($LASTEXITCODE -ne 0) { throw 'Không tạo được file cài.' }

$major = (Get-Item -LiteralPath (Join-Path $appDir 'SnippingToolApp.exe')).VersionInfo.FileMajorPart
$setup = Get-Item -LiteralPath (Join-Path $OutputDir ('SnippingTool_v{0:00}.exe' -f $major))

# 4. Dọn thư mục tạm. Nếu có lỗi ở trên thì thư mục này vẫn còn để xem lại.
if (-not $KeepWorkDir) {
    Remove-Item -LiteralPath $appDir -Recurse -Force
    if (-not (Get-ChildItem -LiteralPath $WorkDir -Force | Select-Object -First 1)) { Remove-Item -LiteralPath $WorkDir }
}

'Đã tạo {0} ({1:N1} MB, kèm .NET {2}).' -f $setup.FullName, ($setup.Length / 1MB), $runtime
