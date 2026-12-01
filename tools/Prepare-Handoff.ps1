param([string]$Destination = 'handoff')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$sourceRoot = Split-Path $PSScriptRoot -Parent
$destinationRoot = [IO.Path]::GetFullPath((Join-Path $sourceRoot $Destination))
New-Item -ItemType Directory -Path $destinationRoot -Force | Out-Null
$roots = @('QLBA.web', 'QLBA.Tests', 'tools', 'docs')
$files = @('QLBA.slnx', 'global.json', '.gitignore', 'README.md', 'README-BAN-GIAO.md',
    'HUONG-DAN-NGUOI-MOI.md', 'KIEM-TRA.bat', 'CHAY-UNGDUNG.bat', 'HANDOFF-STATUS-20261201.md')
$relativeFiles = [Collections.Generic.List[string]]::new()
foreach ($folder in $roots) {
    Get-ChildItem -LiteralPath (Join-Path $sourceRoot $folder) -Recurse -File -Force |
        Where-Object {
            $_.FullName.Substring($sourceRoot.Length + 1) -notmatch '(^|\\)(bin|obj|\.git|\.vs|\.codex|\.agents)(\\|$)' -and
            $_.Name -notmatch '(\.user|\.suo|\.tmp|\.bak|\.mdf|\.ldf|\.db|\.pfx|\.key|\.pem)$' -and
            $_.Name -notmatch '^(\.env|secrets\.)'
        } | ForEach-Object { $relativeFiles.Add($_.FullName.Substring($sourceRoot.Length + 1).Replace('\', '/')) }
}
foreach ($file in $files) {
    if (Test-Path -LiteralPath (Join-Path $sourceRoot $file)) { $relativeFiles.Add($file) }
}
$manifest = foreach ($relative in ($relativeFiles | Sort-Object -Unique)) {
    $owner = 'shared-review'
    if ($relative -match '^QLBA.web/(Controllers|Views|ViewModels)/(CouncilPrice|ExpenseSettings|Ingredient|Inventory|StockCount|StockImport|StockIssue|Supplier)' -or
        $relative -match '^QLBA.web/(Services/(CouncilPrice|Inventory|PriceResolution|StockCount|StockSuggestion)|Data/InventoryModelConfiguration|Data/Migrations/\d+_TuanAnh)' -or
        $relative -match '^QLBA.Tests/(CouncilPrice|Inventory|PriceResolution|StockCount|StockSuggestion)' -or
        $relative -match '^QLBA.web/Models/(CauHinhChiPhiBep|ChiTietKiemKe|ChiTietNhapKho|ChiTietXuatKho|DonViTinh|GiaHoiDong|Kho|NguyenLieu\.cs|NhaCungCap|PhieuKiemKe|PhieuNhapKho|PhieuXuatKho|TrangThaiChungTu|TrangThaiKiemKe|VanBanGia)') {
        $owner = 'tuan-anh-inventory'
    } elseif ($relative -match '^QLBA.web/(Controllers|Views|ViewModels)/(Dish|PurchasePlan|WeeklyMenu)' -or
        $relative -match '^QLBA.web/(Services/(PurchasePlan|StockPurchaseRecommendation|WeeklyMenu)|Data/WeeklyMenuModelConfiguration|Data/Migrations/\d+_(QuocCuong|WeeklyMenuDishOrder))' -or
        $relative -match '^QLBA.Tests/(PurchasePlan|StockPurchaseRecommendation|WeeklyMenu)' -or
        $relative -match '^QLBA.web/Models/(ChiTietDuChi|DuChiMuaHang|LoaiMonAn|MonAn|NguyenLieuMonAn|ThucDon|TrangThaiDuChi|TrangThaiThucDon)') {
        $owner = 'quoc-cuong-menu'
    }
    [pscustomobject]@{ Path = $relative; Owner = $owner; SHA256 = (Get-FileHash -LiteralPath (Join-Path $sourceRoot $relative) -Algorithm SHA256).Hash }
}
$manifest | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $destinationRoot 'SOURCE-MANIFEST.json') -Encoding UTF8
$checksums = foreach ($recipient in @('DuongTuanAnh', 'TranQuocCuong')) {
    $zipPath = Join-Path $destinationRoot "$recipient-source.zip"
    if (Test-Path -LiteralPath $zipPath) { throw "Package already exists: $zipPath. Choose a new destination." }
    $zip = [IO.Compression.ZipFile]::Open($zipPath, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($item in $manifest) {
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $sourceRoot $item.Path), $item.Path) | Out-Null
        }
        $entry = $zip.CreateEntry('RECIPIENT.txt')
        $writer = [IO.StreamWriter]::new($entry.Open())
        try {
            $writer.WriteLine("Recipient: $recipient")
            $writer.WriteLine('This is the complete integrated working source, not a standalone c55df15 checkout.')
            $writer.WriteLine('Only commit files in your ownership manifest; review shared files with the team.')
        } finally { $writer.Dispose() }
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $destinationRoot 'SOURCE-MANIFEST.json'), 'SOURCE-MANIFEST.json') | Out-Null
    } finally { $zip.Dispose() }
    $verification = [IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        foreach ($entry in $verification.Entries) {
            if ($entry.FullName -match '(^|/)(\.git|\.vs|bin|obj)(/|$)|\.(user|tmp|bak|mdf|ldf|pfx|key|pem)$') {
                throw "Forbidden artifact in package: $($entry.FullName)"
            }
        }
    } finally { $verification.Dispose() }
    '{0}  {1}' -f (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash, [IO.Path]::GetFileName($zipPath)
}
$checksums | Set-Content (Join-Path $destinationRoot 'SHA256SUMS.txt') -Encoding ASCII
Write-Output "Prepared two packages with $($manifest.Count) source files each: $destinationRoot"
