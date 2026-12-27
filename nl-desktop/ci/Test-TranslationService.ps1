$ErrorActionPreference = 'Stop'
$desktop = Split-Path $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$work = Join-Path $env:RUNNER_TEMP ('nl-service-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
try {
    $dll = Join-Path $work 'NexaLink.Translation.Shared.dll'
    $exe = Join-Path $work 'TranslationServiceTests.exe'
    $prefs = Join-Path $desktop 'src\Translation\TranslationPreferences.cs'
    $service = Join-Path $desktop 'src\Translation\TranslationService.cs'
    $tests = Join-Path $desktop 'tests\TranslationServiceTests.cs'
    $compile = @('/nologo','/target:library','/platform:anycpu','/langversion:5','/reference:System.Xml.Linq.dll','/reference:System.Xml.dll',('/out:' + $dll),$prefs,$service)
    & $csc @compile
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dll)) { throw 'Translation service compilation failed' }
    $testArgs = @('/nologo','/target:exe','/platform:x64','/langversion:5',('/reference:' + $dll),('/out:' + $exe),$tests)
    & $csc @testArgs
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $exe)) { throw 'Translation service test compilation failed' }
    & $exe
    if ($LASTEXITCODE -ne 0) { throw 'Translation service tests failed' }
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}
