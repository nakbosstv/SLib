$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$proj = Join-Path $root "SLib.DesktopApp\SLib.DesktopApp.csproj"
$outDir = Join-Path $root "publish\SLib-Portable-win-x64"
$zipPath = Join-Path $root "publish\SLib-Portable-win-x64.zip"

if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

Write-Host "Publishing SLib self-contained portable package (win-x64)..." -ForegroundColor Cyan
dotnet publish $proj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o $outDir

$guide = @"
===========================================================
   SLib — PHẦN MỀM QUẢN LÝ THƯ VIỆN (BẢN PORTABLE)
===========================================================

CÁCH CHẠY NHANH (KHÔNG CẦN CÀI .NET HAY VISUAL STUDIO):
1. Giải nén toàn bộ file ZIP này ra một thư mục trên máy tính.
2. Nhấp đúp chuột vào file: SLib.DesktopApp.exe
   (Ngay lần mở đầu tiên, ứng dụng sẽ TỰ ĐỘNG tạo biểu tượng
   "SLib - Quản lý thư viện" ngoài màn hình Desktop để lần sau
   mở nhanh chỉ bằng 1 cú nhấp đúp!)

LẦN ĐẦU TIÊN MỞ ỨNG DỤNG:
- Nếu máy tính đã có SQL Server / LocalDB: ứng dụng TỰ ĐỘNG tạo
  cơ sở dữ liệu, nạp sẵn dữ liệu sách mẫu và mở thẳng vào làm việc.
- Nếu máy chưa có SQL Server: ứng dụng sẽ hiện hướng dẫn 2 bước
  với nút "Tải Microsoft SQL LocalDB" -> cài đặt Next -> Next -> Finish
  rồi bấm "Tự động thiết lập lại" là sử dụng được ngay!

ĐỔI NGÔN NGỮ (TIẾNG VIỆT / ENGLISH):
- Bấm nút "Cài đặt hệ thống" ở góc dưới bên trái màn hình.
"@
Set-Content -Path (Join-Path $outDir "HUONG_DAN_CHAY.txt") -Value $guide -Encoding UTF8

Write-Host "Creating ZIP archive for GitHub Releases..." -ForegroundColor Cyan
Compress-Archive -Path (Join-Path $outDir "*") -DestinationPath $zipPath -Force

$sizeMb = [Math]::Round((Get-Item $zipPath).Length / 1MB, 2)
Write-Host "DONE! Portable package ready: $zipPath ($sizeMb MB)" -ForegroundColor Green
