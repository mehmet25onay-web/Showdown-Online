@echo off
rem Showdown baslatici: projeyi indirir, Unity 6.3'u bulur ve oyunu acar.
rem Asil islem asagidaki PowerShell bolumunde; Not Defteri ile acip okuyabilirsin.
title Showdown
rem Tek satirda bitiyor: guncelleme bu dosyayi da yenileyebilir, sonrasi okunmamali.
chcp 65001 >nul
set "SHOWDOWN_SELF=%~f0"
powershell -NoProfile -ExecutionPolicy Bypass -Command "Invoke-Expression ((Get-Content -LiteralPath $env:SHOWDOWN_SELF -Raw -Encoding UTF8) -split '#=== POWERSHELL ===')[-1]" & echo. & pause & exit /b
#=== POWERSHELL ===
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
try { [Console]::OutputEncoding = [Text.Encoding]::UTF8 } catch { }
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor 3072

$Surum = '6000.3.31f1'
$Kaynak = 'https://codeload.github.com/mehmet25onay-web/Showdown-Online/zip/refs/heads/claude/great-hamilton-nmnj16'

function Yaz($metin, $renk = 'Gray') { Write-Host $metin -ForegroundColor $renk }
function Sor($soru) { return (Read-Host "$soru (E/H)") -match '^\s*[eEyY]' }

# Proje bu dosyanın yanındaysa onu, değilse kullanıcı klasöründekini kullan.
function Proje-Bul {
    $yani = Split-Path -Parent $env:SHOWDOWN_SELF
    if (Test-Path -LiteralPath (Join-Path $yani 'Assets/Showdown')) { return $yani }
    return (Join-Path $env:USERPROFILE 'Showdown-Online')
}

function Proje-Indir($klasor) {
    $gecici = Join-Path ([IO.Path]::GetTempPath()) ('showdown-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
    New-Item -ItemType Directory -Path $gecici | Out-Null
    try {
        Yaz 'Proje indiriliyor (yaklaşık 50 MB)...'
        $zip = Join-Path $gecici 'proje.zip'
        Invoke-WebRequest -Uri $Kaynak -OutFile $zip -UseBasicParsing
        Yaz 'Dosyalar açılıyor...'
        Expand-Archive -LiteralPath $zip -DestinationPath (Join-Path $gecici 'z')
        $kok = Get-ChildItem -LiteralPath (Join-Path $gecici 'z') -Directory | Select-Object -First 1
        if (-not (Test-Path -LiteralPath $klasor)) { New-Item -ItemType Directory -Path $klasor | Out-Null }
        Get-ChildItem -LiteralPath $kok.FullName -Force | Copy-Item -Destination $klasor -Recurse -Force
    }
    finally { Remove-Item -LiteralPath $gecici -Recurse -Force -ErrorAction SilentlyContinue }
}

# Bilgisayardaki en yeni Unity 6000.3.x
function Unity-Bul {
    $yerler = @((Join-Path $env:ProgramFiles 'Unity/Hub/Editor'))
    $ayar = Join-Path $env:APPDATA 'UnityHub/secondaryInstallPath.json'
    if (Test-Path -LiteralPath $ayar) {
        $ek = (Get-Content -LiteralPath $ayar -Raw -Encoding UTF8).Trim().Trim('"').Replace('\\', '\')
        if ($ek) { $yerler += $ek }
    }
    $bulunan = @()
    foreach ($yer in $yerler) {
        if (-not (Test-Path -LiteralPath $yer)) { continue }
        foreach ($s in Get-ChildItem -LiteralPath $yer -Directory -Filter '6000.3.*') {
            $exe = Join-Path $s.FullName 'Editor/Unity.exe'
            if ((Test-Path -LiteralPath $exe) -and $s.Name -match '^6000\.3\.(\d+)f') {
                $bulunan += New-Object PSObject -Property @{ Ad = $s.Name; Exe = $exe; No = [int]$Matches[1] }
            }
        }
    }
    return $bulunan | Sort-Object No -Descending | Select-Object -First 1
}

function Unity-Kur {
    $hub = Join-Path $env:ProgramFiles 'Unity Hub/Unity Hub.exe'
    if (-not (Test-Path -LiteralPath $hub)) {
        Yaz 'Unity Hub bulunamadı. İndirme sayfasını açıyorum. Hub''ı kur, giriş yap, sonra bu dosyaya tekrar çift tıkla.' 'Yellow'
        Start-Process 'https://unity.com/download'
        return
    }
    if (-not (Sor "Unity 6.3 ($Surum) kurulu değil. Şimdi kurulsun mu? Birkaç GB iner")) { return }
    Yaz 'Unity kuruluyor. Uzun sürer, bu pencereyi kapatma. Windows izin sorarsa Evet de.'
    # Hub çıktısını yazı olarak yakala; komut hata verse de aşağıda sonucu dosyadan kontrol ediyoruz.
    try { & $hub -- --headless install --version $Surum 2>&1 | ForEach-Object { Write-Host "  $_" } } catch { Write-Host "  $_" }
}

try {
    Yaz '=== SHOWDOWN ===' 'Yellow'
    $proje = Proje-Bul
    if (-not (Test-Path -LiteralPath (Join-Path $proje 'Assets/Showdown'))) { Proje-Indir $proje }
    elseif (Sor 'Proje zaten var. En yeni sürüm indirilsin mi? Önce Unity''yi kapat. Eklediğin dosyalar kalır, oyunun kendi dosyalarında yaptığın değişiklikler silinir') { Proje-Indir $proje }
    Yaz "Proje: $proje"

    $unity = Unity-Bul
    if (-not $unity) { Unity-Kur; $unity = Unity-Bul }
    if (-not $unity) {
        Yaz "Unity 6.3 hâlâ yok. Unity Hub > Installs > Install Editor bölümünden Unity 6.3 LTS'i kur, sonra bu dosyaya tekrar çift tıkla." 'Red'
        return
    }
    Yaz "Unity: $($unity.Ad)"

    $kayit = Join-Path $proje 'Showdown-Log.txt'
    Start-Process -FilePath $unity.Exe -ArgumentList @('-projectPath', "`"$proje`"", '-logFile', "`"$kayit`"", '-showdownPlay')
    Yaz 'Unity açılıyor. İlk açılış uzun sürer, sonra oyun kendiliğinden başlar.' 'Green'
    Yaz 'Sorun çıkarsa şu klasördeki Showdown-Log.txt ve Showdown-Ekran.png dosyalarını sohbete gönder:'
    Yaz "  $proje"
}
catch { Yaz "Olmadı: $($_.Exception.Message)" 'Red' }
