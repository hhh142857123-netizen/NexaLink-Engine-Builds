$ErrorActionPreference = 'Stop'
if (-not [Environment]::Is64BitOperatingSystem) { throw 'x64 Windows required' }
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc -PathType Leaf)) { throw 'Framework C# compiler missing' }
$work = Join-Path $env:RUNNER_TEMP ('nl-smoke-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
try {
    $source = Join-Path $work 'Smoke.cs'
    $exe = Join-Path $work 'Smoke.exe'
    @'
using System;
using System.Windows.Forms;
using System.Drawing;
internal static class Program {
    private static int Main() {
        if (!Environment.Is64BitProcess) return 1;
        if (!typeof(Form).IsSubclassOf(typeof(Control))) return 2;
        if (new Size(1280, 720).Width != 1280) return 3;
        Console.WriteLine("PASS: x64 C# 5 / .NET Framework / WinForms references");
        return 0;
    }
}
'@ | Set-Content -LiteralPath $source -Encoding UTF8
    $compilerArgs = @('/nologo','/target:exe','/platform:x64','/langversion:5','/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll',('/out:' + $exe),$source)
    & $csc @compilerArgs
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Smoke compilation failed' }
    & $exe
    if ($LASTEXITCODE -ne 0) { throw 'Smoke execution failed' }
    Write-Host '[PASS] Toolchain only; real NL build and desktop acceptance pending'
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}
