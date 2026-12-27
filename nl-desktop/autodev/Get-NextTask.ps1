param([string]$QueuePath = (Join-Path $PSScriptRoot 'queue.json'))
$ErrorActionPreference = 'Stop'
$q = Get-Content -LiteralPath $QueuePath -Raw | ConvertFrom-Json
if ($q.schema -ne 1 -or $q.branch -cne 'nl-desktop-cloud') { throw 'Invalid queue identity' }
$byId = @{}
$states = @('offline_passed','accepted','ready','pending','blocked')
foreach ($t in $q.tasks) {
    if (-not $t.id -or $byId.ContainsKey($t.id) -or $states -notcontains $t.state) { throw 'Invalid task' }
    if ($t.state -in @('offline_passed','accepted') -and [long]$t.run -le 0) { throw 'Missing evidence run' }
    $byId[$t.id] = $t
}
foreach ($t in $q.tasks) {
    foreach ($d in $t.depends) {
        if (-not $byId.ContainsKey($d) -or $d -eq $t.id) { throw 'Invalid dependency' }
    }
}
# Reject dependency cycles before selecting work.
$visiting = @{}; $visited = @{}
function Visit-Task([string]$Id) {
    if ($visiting.ContainsKey($Id)) { throw 'Dependency cycle' }
    if ($visited.ContainsKey($Id)) { return }
    $visiting[$Id] = $true
    foreach ($d in $byId[$Id].depends) { Visit-Task $d }
    $visiting.Remove($Id)
    $visited[$Id] = $true
}
foreach ($t in $q.tasks) { Visit-Task $t.id }
$next = $null
foreach ($t in $q.tasks) {
    if ($t.state -notin @('ready','pending')) { continue }
    $eligible = $true
    foreach ($d in $t.depends) {
        $allowed = @('accepted')
        if ($t.id -eq 'T2-C') { $allowed += 'offline_passed' }
        if ($byId[$d].state -notin $allowed) { $eligible = $false }
    }
    if ($eligible) { $next = $t; break }
}
if ($null -ne $next) {
    [pscustomobject]@{status='ready';task=$next.id;goal=$next.goal} | ConvertTo-Json -Compress
} else {
    [pscustomobject]@{status='no_ready_task';blocked=@($q.tasks | Where-Object {$_.state -eq 'blocked'} | ForEach-Object {$_.id})} | ConvertTo-Json -Compress
}
