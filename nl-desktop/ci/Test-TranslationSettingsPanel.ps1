$ErrorActionPreference = 'Stop'
$desktop = Split-Path $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$work = Join-Path $env:RUNNER_TEMP ('nl-panel-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
try {
    $dll = Join-Path $work 'NexaLink.Translation.Settings.dll'
    & $csc /nologo /codepage:65001 /target:library /langversion:5 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Xml.Linq.dll /reference:System.Xml.dll ("/out:" + $dll) (Join-Path $desktop 'src\Translation\TranslationPreferences.cs') (Join-Path $desktop 'src\Translation\TranslationSettingsPanel.cs')
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dll)) { throw 'Settings panel compile failed' }
    $exe = Join-Path $work 'PanelTests.exe'
    & $csc /nologo /target:exe /platform:x64 /langversion:5 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll ("/reference:" + $dll) ("/out:" + $exe) (Join-Path $desktop 'tests\TranslationSettingsPanelTests.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Panel tests compilation failed' }
    & $exe
    if ($LASTEXITCODE -ne 0) { throw 'Panel behavior tests failed' }
    Write-Host 'Interactive visual acceptance pending'
} finally { Remove-Item -LiteralPath $work -Recurse -Force }
