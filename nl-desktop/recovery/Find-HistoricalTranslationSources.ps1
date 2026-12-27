[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string] $Root,
    [Parameter(Mandatory=$true)][string] $OutputDirectory
)
$ErrorActionPreference = 'Stop'
# Fixed, previously identified build locations only. No recursive project scan.
$stages = @(
    @{Name='M21C-TranslationCore-20261227-002703'; Kind='Translation'},
    @{Name='M21CR3-20261227-003046'; Kind='Translation'},
    @{Name='M21CR3-20261227-003143'; Kind='Translation'},
    @{Name='M21D-20261227-003800'; Kind='Translation'},
    @{Name='M21E-20261227-004009'; Kind='Translation'},
    @{Name='M22-20261227-005725'; Kind='Translation'},
    @{Name='M24-20261227-010204'; Kind='Translation'},
    @{Name='M28B3RESUME-20261227-025251'; Kind='Controller'},
    @{Name='M28B3C-20261227-023706'; Kind='Controller'},
    @{Name='M28B3A-20261227-022733'; Kind='Controller'}
)
$rootPath = (Get-Item -LiteralPath $Root -ErrorAction Stop).FullName
if (-not (Test-Path -LiteralPath $rootPath -PathType Container)) { throw 'Root is not a directory.' }
# Refuse reparse points on the selected source path and its ancestor directories.
function Assert-OrdinaryPath([string]$Path) {
    $item = Get-Item -LiteralPath $Path -Force
    while ($null -ne $item) {
        if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
            throw 'Reparse point encountered; source inventory stopped.'
        }
        if ($item -is [IO.FileInfo]) { $item = $item.Directory }
        else { $item = $item.Parent }
    }
}
Assert-OrdinaryPath $rootPath
if (Test-Path -LiteralPath $OutputDirectory) { throw 'Output directory already exists; use a new path.' }
$builds = Join-Path $rootPath '04_Builds'
if (-not (Test-Path -LiteralPath $builds -PathType Container)) { throw 'Known build directory missing.' }
Assert-OrdinaryPath $builds
$selected = @()
$missing = @()
foreach ($stage in $stages) {
    $stagePath = Join-Path $builds $stage.Name
    if (-not (Test-Path -LiteralPath $stagePath -PathType Container)) { $missing += $stage.Name; continue }
    Assert-OrdinaryPath $stagePath
    foreach ($relative in @('', 'src', 'src\Translation', 'Controller', 'Controller\src')) {
        $folder = if ($relative) { Join-Path $stagePath $relative } else { $stagePath }
        if (-not (Test-Path -LiteralPath $folder -PathType Container)) { continue }
        Assert-OrdinaryPath $folder
        foreach ($file in @(Get-ChildItem -LiteralPath $folder -File -Filter '*.cs')) {
            if ($file.Name -match '(?i)secret|credential|password|token|privatekey|session|accountstore|identity|auth') { continue }
            $matchesName = if ($stage.Kind -eq 'Translation') { $file.Name -match '(?i)translat|translator|provider' }
            else { $file.Name -match '(?i)program|mainform|navigation|layout|signal|recover|translat' }
            if (-not $matchesName) { continue }
            Assert-OrdinaryPath $file.FullName
            $selected += [PSCustomObject]@{
                Stage = $stage.Name
                Kind = $stage.Kind
                Name = $file.Name
                Source = $file.FullName
                RelativePath = $file.FullName.Substring($rootPath.TrimEnd('\').Length+1)
                Length = $file.Length
                SHA256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
            }
        }
    }
}
if ($selected.Count -eq 0) { throw 'No matching source found in targeted historical locations.' }
# Metadata only: no source file contents, executables, chat records or account data copied.
# Keep this report local; its paths and hashes need not be posted publicly.
New-Item -ItemType Directory -Path $OutputDirectory | Out-Null
$selected | Select-Object Stage, Kind, Name, RelativePath, Length, SHA256 |
    Export-Csv -LiteralPath (Join-Path $OutputDirectory 'SourceCandidates.csv') -Encoding UTF8 -NoTypeInformation
@{
    Scope = 'Source metadata only; no code exported or uploaded'
    TranslationCandidates = @($selected | Where-Object Kind -eq 'Translation').Count
    ControllerCandidates = @($selected | Where-Object Kind -eq 'Controller').Count
    MissingStages = $missing
    Acceptance = 'PENDING: review actual provider contract and full controller source privately'
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $OutputDirectory 'RecoveryStatus.json') -Encoding UTF8
Write-Host ('[PASS] Targeted source candidates recorded: ' + $selected.Count)
Write-Host '[PENDING] Real engine and full controller verification; no source uploaded.'
