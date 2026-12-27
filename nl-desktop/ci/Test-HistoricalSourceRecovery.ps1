$ErrorActionPreference = 'Stop'
$fixture = Join-Path $env:RUNNER_TEMP ('nl-recovery-fixture-' + [Guid]::NewGuid().ToString('N'))
try {
    $root = Join-Path $fixture 'project'
    $translator = Join-Path $root '04_Builds\M21C-TranslationCore-20261227-002703\src'
    $controller = Join-Path $root '04_Builds\M28B3RESUME-20261227-025251'
    New-Item -ItemType Directory -Path $translator,$controller -Force | Out-Null
    Set-Content -LiteralPath (Join-Path $translator 'TranslationService.cs') -Value 'class T {}'
    Set-Content -LiteralPath (Join-Path $translator 'TranslationCredential.cs') -Value 'fixture'
    Set-Content -LiteralPath (Join-Path $translator 'messages.db') -Value 'fixture'
    Set-Content -LiteralPath (Join-Path $controller 'MainForm.cs') -Value 'class C {}'
    $output = Join-Path $fixture 'report'
    & (Join-Path (Split-Path $PSScriptRoot) 'recovery\Find-HistoricalTranslationSources.ps1') -Root $root -OutputDirectory $output
    $rows = @(Import-Csv -LiteralPath (Join-Path $output 'SourceCandidates.csv'))
    if ($rows.Count -ne 2) { throw 'Unexpected source candidate count' }
    if (@($rows | Where-Object Name -match 'Credential|messages').Count -ne 0) { throw 'Out-of-scope files included' }
    if (@(Get-ChildItem -LiteralPath $output -File).Count -ne 2) { throw 'Unexpected report contents' }
    if (@($rows | Where-Object SHA256 -notmatch '^[0-9A-F]{64}$').Count -ne 0) { throw 'Missing hashes' }
    Write-Host 'PASS: targeted source selection, exclusion, manifest and hashes'
    $rejected = $false
    try { & (Join-Path (Split-Path $PSScriptRoot) 'recovery\Find-HistoricalTranslationSources.ps1') -Root $root -OutputDirectory $output } catch { $rejected = $true }
    if (-not $rejected) { throw 'Existing report overwrite allowed' }
    Write-Host 'PASS: prior report preserved'
    $empty = Join-Path $fixture 'empty'
    New-Item -ItemType Directory -Path (Join-Path $empty '04_Builds') -Force | Out-Null
    $rejected = $false
    $emptyReport = Join-Path $fixture 'empty-report'
    try { & (Join-Path (Split-Path $PSScriptRoot) 'recovery\Find-HistoricalTranslationSources.ps1') -Root $empty -OutputDirectory $emptyReport } catch { $rejected = $true }
    if (-not $rejected -or (Test-Path -LiteralPath $emptyReport)) { throw 'Empty source acceptance not rejected' }
    Write-Host 'PASS: missing source stops without empty report'
} finally {
    Remove-Item -LiteralPath $fixture -Recurse -Force
}
