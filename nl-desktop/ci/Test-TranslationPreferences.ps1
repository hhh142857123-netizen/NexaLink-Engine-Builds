$ErrorActionPreference = 'Stop'
$desktop = Split-Path $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$work = Join-Path $env:RUNNER_TEMP ('nl-trans-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
try {
    $dll = Join-Path $work 'NexaLink.Translation.Preferences.dll'
    $exe = Join-Path $work 'TranslationPreferencesTests.exe'
    $source = Join-Path $desktop 'src\Translation\TranslationPreferences.cs'
    $tests = Join-Path $desktop 'tests\TranslationPreferencesTests.cs'
    $compile = @('/nologo','/target:library','/platform:anycpu','/langversion:5','/reference:System.Xml.Linq.dll','/reference:System.Xml.dll',('/out:' + $dll),$source)
    & $csc @compile
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dll)) { throw 'Translation preferences compilation failed' }
    $compileTests = @('/nologo','/target:exe','/platform:x64','/langversion:5',('/reference:' + $dll),('/out:' + $exe),$tests)
    & $csc @compileTests
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $exe)) { throw 'Translation preferences test compilation failed' }
    & $exe
    if ($LASTEXITCODE -ne 0) { throw 'Translation preferences tests failed' }
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}
