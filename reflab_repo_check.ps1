#Requires -Version 5.1
<#
  RefLab - Repository Identity Check  (READ-ONLY / no builds / no tests / no database access)
  Usage:
    powershell -NoProfile -ExecutionPolicy Bypass -File .\reflab_repo_check.ps1 "F:\kkk\acurte testing\Checking the received archive\Extracted"
  Output: on screen + RefLab-RepoCheck-<timestamp>.txt next to this script
#>
param([string]$Root = "", [switch]$FullTree,[switch]$NoPause)

if ([string]::IsNullOrWhiteSpace($Root)) { $Root = (Get-Location).Path }

if (-not (Test-Path -LiteralPath $Root)) { Write-Error "Path not found: $Root"; exit 1 }
$Root = (Resolve-Path -LiteralPath $Root).Path

function Probe([string]$rel) {
  $p = Join-Path -Path $Root -ChildPath $rel
  if (-not (Test-Path -LiteralPath $p)) { return $null }
  return (Get-Item -LiteralPath $p)
}
function TextOf([string]$rel) {
  $p = Join-Path -Path $Root -ChildPath $rel
  if (-not (Test-Path -LiteralPath $p)) { return '' }
  try { return [IO.File]::ReadAllText($p) } catch { return '' }
}
function First([string[]]$files, [string]$pattern) {
  foreach ($f in $files) { $t = TextOf $f; if ($t -match $pattern) { return [bool]::TrueString } }
  return $false
}

$L = New-Object Collections.Generic.List[string]
$L.Add("=== REFLAB REPOSITORY IDENTITY CHECK ===")
$L.Add("Folder     : $Root")
$L.Add("Run (UTC)  : " + [DateTime]::UtcNow.ToString("yyyy-MM-dd HH:mm:ss"))

# --- 1. locate the real project root (the folder that holds RefLab.sln) ---
$sln = Get-ChildItem -LiteralPath $Root -Filter *.sln -Recurse -ErrorAction SilentlyContinue |
       Where-Object { $_.Name -like 'RefLab*' } | Select-Object -First 5
if (-not $sln) { $sln = Get-ChildItem -LiteralPath $Root -Filter *.sln -Recurse -ErrorAction SilentlyContinue | Select-Object -First 5 }
if (-not $sln) {
  $L.Add("OUTCOME    : NOT a .NET solution (no .sln found under this folder).")
  $L.Add("             Most likely this is the OUTER extracted folder. Re-run on the inner folder")
  $L.Add("             that contains RefLab.sln (usually ...\RefLab_Test).")
} else {
  foreach ($s in $sln) {
    $base = $s.DirectoryName
    $L.Add("")
    $L.Add("--- SOLUTION: " + $s.FullName)
    try { $di = New-Object IO.DriveInfo($base.Substring(0,1))
          $L.Add("    drive " + $di.Name + " free : " + [math]::Round($di.AvailableFreeSpace/1GB,1) + " GB") } catch {}

    # top-level markers
    $marks = @('Directory.Build.props','global.json','.runsettings','AGENTS.md','IDEA.md','README.md',
               'scripts\run_test_suite.ps1','scripts\build_offline_package.ps1','src','tests','Docs','tools','evidence','Docs\testing')
    foreach ($m in $marks) {
      $it = Probe (Join-Path -Path $base -ChildPath $m)
      if ($it) { $L.Add("    [OK]    " + $m.PadRight(34) + " " + $it.LastWriteTimeUtc.ToString("yyyy-MM-dd HH:mm") + " UTC") }
      else     { $L.Add("    [MISS]  " + $m) }
    }

    # version
    $props = TextOf (Join-Path -Path $base -ChildPath 'Directory.Build.props')
    $ver = 'unknown'
    if ($props -match '<Version>([^<]+)</Version>') { $ver = $Matches[1] }
    $L.Add("    product version    : $ver")

    # counts
    $mig = @(Get-ChildItem -LiteralPath $base -Recurse -Filter '*.cs' -ErrorAction SilentlyContinue |
             Where-Object { $_.FullName -match 'Persistence\\Migrations\\' -and $_.Name -notlike '*.Designer.cs' -and $_.Name -notlike '*Snapshot*' })
    $L.Add("    EF migrations      : " + $mig.Count)
    if ($mig.Count) { $L.Add("    latest migration   : " + ($mig | Sort-Object Name | Select-Object -Last 1).Name) }

    $projs = @(Get-ChildItem -LiteralPath $base -Recurse -Filter '*.csproj' -ErrorAction SilentlyContinue |
               Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
    $L.Add("    projects (.csproj) : " + $projs.Count)
    $L.Add("    test projects      : " + ((($projs | Where-Object { $_.Directory.FullName -match '\\tests\\' }).Directory.Name | Sort-Object -Unique) -join ', '))

    $src = @(Get-ChildItem -LiteralPath (Join-Path -Path $base -ChildPath 'src') -Recurse -Filter '*.cs' -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
    $L.Add("    src .cs files      : " + $src.Count)

    # remediation fingerprints
    $fp = [ordered]@{
      'REM-02 concurrency tokens beyond 3 tables' = { @(Get-ChildItem -LiteralPath $base -Recurse -Filter '*.cs' -ErrorAction SilentlyContinue | Where-Object { $_.FullName -match 'Persistence\\Configurations\\' } | ForEach-Object { [IO.File]::ReadAllText($_.FullName) } | Select-String 'IsConcurrencyToken' -AllMatches | ForEach-Object { $_.Matches.Count } | Measure-Object -Sum).Sum }.Invoke()
      'REM-06 /FEATURES=SQLEngine (fixed)'        = { if ((TextOf (Join-Path -Path $base -ChildPath 'src\RefLab.Infrastructure\Deployment\Server\SqlExpressSetup.cs')) -match 'Features\s*=\s*"SQLEngine"') {'yes'} elseif ((TextOf (Join-Path -Path $base -ChildPath 'src\RefLab.Infrastructure\Deployment\Server\SqlExpressSetup.cs')) -match 'RS,Tools') {'old buggy value'} else {'file missing'} }.Invoke()
      'REM-04 R04/R05 NULL filter'                = { if (((TextOf (Join-Path -Path $base -ChildPath 'scripts\reconciliation\R04_PatientOrders_LegacyIdentifier_Duplicates.sql')) -match 'IS NOT NULL') -and ((TextOf (Join-Path -Path $base -ChildPath 'scripts\reconciliation\R05_PatientOrders_Barcode_Duplicates.sql')) -match 'IS NOT NULL')) {'yes'} else {'no / file missing'} }.Invoke()
      'REM-08 app.manifest PerMonitorV2'          = { if (Probe (Join-Path -Path $base -ChildPath 'src\RefLab.Presentation\app.manifest')) { if ((TextOf (Join-Path -Path $base -ChildPath 'src\RefLab.Presentation\app.manifest')) -match 'PerMonitorV2') {'yes'} else {'manifest exists, no PerMonitorV2'} } else {'no manifest'} }.Invoke()
      'REM-08 global exception handlers'          = { if ((TextOf (Join-Path -Path $base -ChildPath 'src\RefLab.Presentation\App.xaml.cs')) -match 'DispatcherUnhandledException') {'yes'} else {'no'} }.Invoke()
      'REM-01 sequence UPDLOCK/HOLDLOCK'          = { if ((TextOf (Join-Path -Path $base -ChildPath 'src\RefLab.Infrastructure\Persistence\DatabaseSequenceAllocator.cs')) -match 'UPDLOCK|HOLDLOCK|MERGE') {'yes'} else {'NOT DONE'} }.Invoke()
      'REM-03 EnableRetryOnFailure'               = { if ((TextOf (Join-Path -Path $base -ChildPath 'src\RefLab.Infrastructure\InfrastructureServiceCollectionExtensions.cs')) -match 'EnableRetryOnFailure') {'yes'} else {'NOT DONE'} }.Invoke()
      'D6/D7 archival + size alerts + log purge'  = { @(Get-ChildItem -LiteralPath $base -Recurse -Include '*.cs','*.sql' -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' -and $_.FullName -match 'Archi|Retention|Differential|Alert' }).Count }.Invoke()
    }
    foreach ($k in $fp.Keys) { $L.Add("    " + $k.PadRight(46) + ": " + $fp[$k]) }

    # git?
    if (Test-Path -LiteralPath (Join-Path -Path $base -ChildPath '.git')) {
      $L.Add("    .git present       : yes")
      $head = Join-Path -Path $base -ChildPath '.git\HEAD'
      if (Test-Path -LiteralPath $head) { $L.Add("    HEAD ref           : " + (Get-Content -LiteralPath $head -Raw).Trim()) }
      $log = Join-Path -Path $base -ChildPath '.git\logs\HEAD'
      if (Test-Path -LiteralPath $log) {
        $lines = Get-Content -LiteralPath $log
        $L.Add("    reflog entries     : " + $lines.Count)
        $L.Add("    last recorded move : " + ($lines | Select-Object -Last 1))
      }
    } else { $L.Add("    .git present       : NO (this copy has no Git history -> untraceable baseline)") }

    # newest / oldest source file  = when work stopped
    if ($src.Count) {
      $n = $src | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 3
      $L.Add("    newest src files (UTC):")
      foreach ($f in $n) { $L.Add("        " + $f.LastWriteTimeUtc.ToString("yyyy-MM-dd HH:mm") + "  " + $f.Name) }
    }
    $any = @(Get-ChildItem -LiteralPath $base -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '\\(bin|obj|\.vs)\\' } | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 3)
    if ($any.Count) {
      $L.Add("    newest ANY file (UTC):")
      foreach ($f in $any) { $L.Add("        " + $f.LastWriteTimeUtc.ToString("yyyy-MM-dd HH:mm") + "  " + $f.FullName.Replace($base,'.')) }
    }

    # agent deliverable markers
    foreach ($pat in @('RefLab_Test_Completed.zip','RefLab_Execution_and_Repair_Report.md','*Execution*Report*.md','*Unselected*')) {
      $h = @(Get-ChildItem -LiteralPath $Root -Recurse -Filter $pat -ErrorAction SilentlyContinue | Select-Object -First 2)
      foreach ($x in $h) { $L.Add("    [AGENT OUTPUT?] " + $x.FullName.Replace($Root,'.') + "  " + $x.LastWriteTimeUtc.ToString("yyyy-MM-dd HH:mm") + " UTC") }
    }

    # verdict
    $v = @()
    if ($ver -eq '0.3.0') { $v += "v0.3.0" }
    if ($mig.Count -le 17 -and -not (Probe (Join-Path -Path $base -ChildPath '.runsettings'))) { $v += "PRE-audit baseline (older than 7701d0c / close to Ref-Lab@26-12)" }
    elseif ($mig.Count -le 17 -and (Probe (Join-Path -Path $base -ChildPath 'Docs\testing'))) { $v += "AUDITED baseline 7701d0c (Phase 0-3 planning docs inside)" }
    elseif ($mig.Count -ge 18) { $v += "POST-remediation copy (matches GitHub 0d97d29 family)" }
    else { $v += "intermediate / needs manual reading" }
    $L.Add("    >>> VERDICT: " + ($v -join ' | '))
  }
}

$txt = $L -join [Environment]::NewLine
Write-Host $txt
$out = Join-Path -Path $PSScriptRoot -ChildPath ("RefLab-RepoCheck-" + [DateTime]::Now.ToString("yyyyMMdd-HHmmss") + ".txt")
Set-Content -LiteralPath $out -Value $txt -Encoding UTF8
Write-Host ""
Write-Host "Report saved to: $out"
if ($NoPause) { exit 0 }
Read-Host "Press ENTER to close"
