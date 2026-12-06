#Requires -Version 7
<#
The done set of a PR (docs/testing.md). Four parts, one result line for each part:
  a  build:     dotnet run solution.cs, then a full build of Umpire.slnx
  b  tests:     dotnet test --solution Umpire.slnx --no-build
  c  warnings:  the warning count of each file is not higher than on main
  d  state:     after a second build, git shows no change in State/ or in the BundleFacts files
The exit code is 1 if a part fails.

The main warnings are cached in artifacts/done-gate/main-<sha>.warnings.json, where <sha> is
the merge base of HEAD and origin/main. If no cache file exists for that SHA, the script builds
main in a temporary worktree (artifacts/done-gate/.main-wt, a dot folder, so solution.cs skips it), writes the cache file, deletes the
worktree and deletes the cache files of other SHAs. -RefreshMain builds main again.
#>
param(
    [switch]$RefreshMain
)

$ErrorActionPreference = 'Stop'
$root = (git -C $PSScriptRoot rev-parse --show-toplevel).Trim()
$gateDir = Join-Path $root 'artifacts/done-gate'
New-Item -ItemType Directory -Force $gateDir | Out-Null

$env:MSBUILDDISABLENODEREUSE = '1'
$compilerId = '-p:SharedCompilationId=umpire-done-gate'
$results = [ordered]@{}

function Invoke-Build([string]$repo, [string]$log, [switch]$Full) {
    Push-Location $repo
    try {
        dotnet run solution.cs | Out-Null
        if ($LASTEXITCODE -ne 0) { return $false }
        $buildArgs = @('build', 'Umpire.slnx', '-nologo', $compilerId, "-flp:LogFile=$log;WarningsOnly;Verbosity=minimal")
        if ($Full) { $buildArgs += '--no-incremental' }
        dotnet @buildArgs | Out-Host
        return $LASTEXITCODE -eq 0
    }
    finally { Pop-Location }
}

function Get-WarningCounts([string]$log, [string]$repo) {
    $prefix = ($repo -replace '\\', '/').TrimEnd('/') + '/'
    $seen = [System.Collections.Generic.HashSet[string]]::new()
    $counts = @{}
    foreach ($line in Get-Content $log) {
        $match = [regex]::Match($line, '^\s*(?<file>.+?)(\((?<pos>[\d,]+)\))?\s*:\s*warning\s+(?<code>[A-Za-z0-9]+)\s*:\s*(?<text>.*?)(\s*\[[^\]]+\])?\s*$')
        if (-not $match.Success) { continue }
        $file = $match.Groups['file'].Value -replace '\\', '/'
        if ($file.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) { $file = $file.Substring($prefix.Length) }
        $key = "$file|$($match.Groups['pos'].Value)|$($match.Groups['code'].Value)|$($match.Groups['text'].Value)"
        if (-not $seen.Add($key)) { continue }
        $counts[$file] = 1 + ($counts[$file] ?? 0)
    }
    return $counts
}

function Get-MainWarnings {
    git -C $root fetch --quiet origin main
    $sha = (git -C $root merge-base HEAD origin/main).Trim()
    $cache = Join-Path $gateDir "main-$sha.warnings.json"
    if ((Test-Path $cache) -and -not $RefreshMain) {
        return [pscustomobject]@{ Sha = $sha; Counts = (Get-Content $cache -Raw | ConvertFrom-Json -AsHashtable) }
    }
    $worktree = Join-Path $gateDir '.main-wt'
    if (Test-Path $worktree) { git -C $root worktree remove --force $worktree }
    git -C $root worktree add --quiet --detach $worktree $sha
    try {
        $log = Join-Path $gateDir 'main-build.log'
        if (-not (Invoke-Build $worktree $log -Full)) { throw "The build of main $sha failed." }
        $counts = Get-WarningCounts $log $worktree
        $counts | ConvertTo-Json -Depth 2 | Set-Content $cache
        Get-ChildItem $gateDir -Filter 'main-*.warnings.json' | Where-Object FullName -ne $cache | Remove-Item
        return [pscustomobject]@{ Sha = $sha; Counts = $counts }
    }
    finally { git -C $root worktree remove --force $worktree }
}

$log = Join-Path $gateDir 'build.log'
$built = Invoke-Build $root $log -Full
$results['a build'] = if ($built) { 'PASS dotnet run solution.cs, dotnet build Umpire.slnx' } else { 'FAIL dotnet build Umpire.slnx (see the output above)' }

if ($built) {
    Push-Location $root
    try { dotnet test --solution Umpire.slnx --no-build | Out-Host; $tested = $LASTEXITCODE -eq 0 }
    finally { Pop-Location }
    $results['b tests'] = if ($tested) { 'PASS dotnet test --solution Umpire.slnx --no-build' } else { "FAIL dotnet test exit code $LASTEXITCODE" }

    $branchCounts = Get-WarningCounts $log $root
    $main = Get-MainWarnings
    $higher = foreach ($file in $branchCounts.Keys | Sort-Object) {
        $before = $main.Counts[$file] ?? 0
        if ($branchCounts[$file] -gt $before) { "$file $before -> $($branchCounts[$file])" }
    }
    $total = ($branchCounts.Values | Measure-Object -Sum).Sum
    $results['c warnings'] = if ($higher) { "FAIL more warnings than main $($main.Sha.Substring(0, 8)): $($higher -join '; ')" } else { "PASS $total warnings, no file above main $($main.Sha.Substring(0, 8))" }

    $rebuilt = Invoke-Build $root (Join-Path $gateDir 'build2.log')
    $changed = git -C $root status --porcelain -- ':(glob)**/State/**' ':(glob)src/packages/BundleFacts/*.facts.json'
    $results['d state'] = if (-not $rebuilt) { 'FAIL the second build failed' }
        elseif ($changed) { "FAIL changed after the second build: $(($changed | ForEach-Object { $_.Substring(3) }) -join ', ')" }
        else { 'PASS no change in State/ or BundleFacts after the second build' }
}
else {
    foreach ($part in 'b tests', 'c warnings', 'd state') { $results[$part] = 'FAIL not run, the build failed' }
}

Write-Host ''
foreach ($part in $results.Keys) { Write-Host "done-gate $part`: $($results[$part])" }
exit ($results.Values | Where-Object { $_.StartsWith('FAIL') }) ? 1 : 0
