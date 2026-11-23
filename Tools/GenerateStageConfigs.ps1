param([string]$ProjectRoot = 'D:\FinalProject')

$destination = Join-Path $ProjectRoot 'Assets\Resources\Stages'
New-Item -ItemType Directory -Path $destination -Force | Out-Null
$resourceRoot = Join-Path $ProjectRoot 'Assets\Resources'
if (-not (Test-Path -LiteralPath "$resourceRoot.meta")) {
    Set-Content -LiteralPath "$resourceRoot.meta" -Value "fileFormatVersion: 2`nguid: 8e73144ad2f2470b86fe7844c1e43010`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData:`n  assetBundleName:`n  assetBundleVariant:"
}
if (-not (Test-Path -LiteralPath "$destination.meta")) {
    Set-Content -LiteralPath "$destination.meta" -Value "fileFormatVersion: 2`nguid: eeb7323d383c4f2f997ec565523d7a98`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData:`n  assetBundleName:`n  assetBundleVariant:"
}

$themes = @(
    @{ name='Đội hình cơ bản'; enemies=@(1,0,2,3); towers=@(0,3,6,9) },
    @{ name='Tốc độ và bọc giáp'; enemies=@(2,3,0,1,6); towers=@(0,3,6,9) },
    @{ name='Không kích và hồi phục'; enemies=@(4,5,1,2,0); towers=@(0,3,6,9) },
    @{ name='Phá hoại và giáp'; enemies=@(6,3,5,1,2); towers=@(0,3,6,9) },
    @{ name='Áp lực hỗn hợp'; enemies=@(0,1,2,3,4,5,6); towers=@(0,3,6,9) }
)
$traits = @('Chậm, nhiều máu','Bộ binh cân bằng','Rất nhanh, ít máu','Giáp vật lý','Bay, tránh mìn','Hồi máu đồng đội','Vô hiệu hóa tháp','Boss EMP','Boss bão diện rộng')

for ($stage = 1; $stage -le 50; $stage++) {
    $chapter = [int][math]::Floor(($stage - 1) / 10)
    $theme = $themes[$chapter]
    $withinChapter = (($stage - 1) % 10) + 1
    $waves = 3 + [int][math]::Floor(($withinChapter - 1) / 3)
    $credits = 320 + $chapter * 90 + $withinChapter * 15
    $health = [math]::Max(10, 22 - $chapter * 2)
    $lines = [System.Collections.Generic.List[string]]::new()
    $lines.Add('%YAML 1.1')
    $lines.Add('%TAG !u! tag:unity3d.com,2011:')
    $lines.Add('--- !u!114 &11400000')
    $lines.Add('MonoBehaviour:')
    $lines.Add('  m_ObjectHideFlags: 0')
    $lines.Add('  m_CorrespondingSourceObject: {fileID: 0}')
    $lines.Add('  m_PrefabInstance: {fileID: 0}')
    $lines.Add('  m_PrefabAsset: {fileID: 0}')
    $lines.Add('  m_GameObject: {fileID: 0}')
    $lines.Add('  m_Enabled: 1')
    $lines.Add('  m_EditorHideFlags: 0')
    $lines.Add('  m_Script: {fileID: 11500000, guid: fdd5d8c37bcee6349ad6970efc78be5d, type: 3}')
    $lines.Add(('  m_Name: StageConfig_{0:00}' -f $stage))
    $lines.Add('  m_EditorClassIdentifier: Assembly-CSharp::AnutoTD.Data.StageConfigSO')
    $lines.Add("  stageIndex: $stage")
    $lines.Add("  mapIndex: $chapter")
    $lines.Add("  startingCredits: $credits")
    $lines.Add("  baseHealth: $health")
    $lines.Add('  allowedTowers:')
    $towerSets = @(
        @(0,3,6,9), @(0,3), @(6,9), @(0,6,9), @(3,6,9),
        @(0,3,9), @(0,3,6), @(0,9), @(3,6), @(0,3,6,9)
    )
    foreach ($tower in $towerSets[$withinChapter - 1]) { $lines.Add("  - $tower") }
    $types = @($theme.enemies)
    if ($withinChapter -ge 7) { $types += 7 }
    if ($withinChapter -eq 10 -and $chapter -ge 2) { $types += 8 }
    $lines.Add('  enemyPreviews:')
    foreach ($enemy in ($types | Select-Object -Unique)) {
        $lines.Add("  - enemyType: $enemy")
        $lines.Add("    traitDescription: $($traits[$enemy])")
    }
    $lines.Add('  waves:')
    for ($wave = 1; $wave -le $waves; $wave++) {
        $lines.Add("  - waveNumber: $wave")
        $lines.Add(('    bonusCredits: {0}' -f (40 + $chapter * 15 + $wave * 15)))
        $lines.Add('    enemies:')
        $count = 5 + $chapter + $wave * 2 + [int][math]::Floor($withinChapter / 3)
        for ($i = 0; $i -lt $count; $i++) {
            $enemy = $theme.enemies[($i + $wave + $withinChapter) % $theme.enemies.Count]
            if ($wave -eq $waves -and $i -eq ($count - 1) -and $withinChapter -ge 7) {
                $enemy = if ($withinChapter -eq 10 -and $chapter -ge 2) { 8 } else { 7 }
            }
            $delay = if ($i -eq 0) { '0.6' } else { ('{0:0.00}' -f [math]::Max(0.35, 1.2 - $chapter * 0.08 - $withinChapter * 0.025)).Replace(',', '.') }
            $lines.Add("    - enemyType: $enemy")
            $lines.Add("      delayBeforeSpawn: $delay")
        }
    }
    $baseName = 'StageConfig_{0:00}.asset' -f $stage
    $path = Join-Path $destination $baseName
    [System.IO.File]::WriteAllLines($path, $lines, [System.Text.UTF8Encoding]::new($false))
    $meta = "fileFormatVersion: 2`nguid: $([guid]::NewGuid().ToString('N'))`nNativeFormatImporter:`n  externalObjects: {}`n  mainObjectFileID: 11400000`n  userData:`n  assetBundleName:`n  assetBundleVariant:"
    if (-not (Test-Path -LiteralPath "$path.meta")) {
        [System.IO.File]::WriteAllText("$path.meta", $meta + "`n", [System.Text.UTF8Encoding]::new($false))
    }
}
Write-Output "Generated 50 StageConfig assets in $destination"
