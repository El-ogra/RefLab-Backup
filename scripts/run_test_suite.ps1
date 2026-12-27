# =====================================================================
# Ref Lab - the test run of the laboratory, on the machine of the owner.
#
# The suite runs in two tiers, and the two tiers are reported separately:
#
#   1. the tier of the fast feedback, which runs against the in-memory
#      SQLite database of the build agent, and
#   2. the tier of SQL Server, which runs against the SQL Server 2022
#      Express instance of the laboratory, and which is the tier that
#      proves the laboratory works.
#
# The tier of SQL Server is mandatory before a release. A run in which the
# tier of SQL Server was not executed is a run in which the laboratory was
# not proved, and the report says so.
# =====================================================================

[CmdletBinding()]
param(
    # The connection string of the SQL Server instance of the laboratory.
    # The suite creates a database of its own on that server and drops it
    # again; it never writes to the database named in the string.
    [string]$SqlServerConnectionString = 'Server=localhost\REFLAB;Database=master;Integrated Security=True;TrustServerCertificate=True',

    # The folder the reports of the run are written to.
    [string]$OutputPath = './test-results',

    # The configuration the runner reads.
    [string]$Configuration = 'Release',

    # When set, the tier of SQL Server is not run at all. The report then
    # says that the tier was not run, and the release verdict is BLOCKED.
    [switch]$SkipSqlServer
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Split-Path -Parent $PSScriptRoot)).Path

Write-Host 'Ref Lab - the test run of the laboratory'
Write-Host ("  Repository   : {0}" -f $repositoryRoot)
Write-Host ("  Configuration: {0}" -f $Configuration)
Write-Host ("  Results      : {0}" -f $OutputPath)

$resultsFolder = Join-Path $repositoryRoot $OutputPath

if (Test-Path $resultsFolder) { Remove-Item $resultsFolder -Recurse -Force }

New-Item -ItemType Directory -Path $resultsFolder -Force | Out-Null

$projects = @(
    'tests/RefLab.Domain.Tests/RefLab.Domain.Tests.csproj',
    'tests/RefLab.Application.Tests/RefLab.Application.Tests.csproj',
    'tests/RefLab.Infrastructure.Tests/RefLab.Infrastructure.Tests.csproj',
    'tests/RefLab.Installer.Tests/RefLab.Installer.Tests.csproj',
    'tests/RefLab.Integration.Tests/RefLab.Integration.Tests.csproj',
    'tests/RefLab.Presentation.Tests/RefLab.Presentation.Tests.csproj'
)

Write-Host 'The solution is built.'

dotnet build RefLab.sln -c $Configuration --nologo | Tee-Object -FilePath (Join-Path $resultsFolder 'build.log')

if ($LASTEXITCODE -ne 0) {
    throw "The solution did not build. The test run is not started."
}

Write-Host 'The tier of the fast feedback runs (the in-memory SQLite database).'

# The variable is cleared, so that the tier cannot reach the laboratory.
$env:REFLAB_TEST_CONNECTION_STRING = $null

$fastTierFailed = 0

foreach ($project in $projects) {
    $name = [System.IO.Path]::GetFileNameWithoutExtension($project)
    $log = Join-Path $resultsFolder ($name + '.fast.log')
    $trx = Join-Path $resultsFolder ($name + '.fast.trx')

    dotnet test $project -c $Configuration --no-build --settings (Join-Path $repositoryRoot '.runsettings') --logger ("trx;LogFileName={0}" -f $name + '.fast.trx') --collect 'XPlat Code Coverage' --results-directory $resultsFolder | Tee-Object -FilePath $log

    if ($LASTEXITCODE -ne 0) { $fastTierFailed++ }
}

$sqlTierStatus = 'NOT RUN'

if ($SkipSqlServer) {
    Write-Host 'The tier of SQL Server was not run, because it was asked not to run.'
    Write-Host '  The release verdict is BLOCKED: the tier of SQL Server was not executed.'
}
else {
    Write-Host 'The tier of SQL Server runs.'

    $env:REFLAB_TEST_CONNECTION_STRING = $SqlServerConnectionString

    $sqlTierFailed = 0

    foreach ($project in $projects) {
        $name = [System.IO.Path]::GetFileNameWithoutExtension($project)
        $log = Join-Path $resultsFolder ($name + '.sqlserver.log')

        dotnet test $project -c $Configuration --no-build --settings (Join-Path $repositoryRoot '.runsettings') --logger ("trx;LogFileName={0}" -f $name + '.sqlserver.trx') --collect 'XPlat Code Coverage' --results-directory $resultsFolder | Tee-Object -FilePath $log

        if ($LASTEXITCODE -ne 0) { $sqlTierFailed++ }
    }

    $env:REFLAB_TEST_CONNECTION_STRING = $null

    if ($sqlTierFailed -eq 0) { $sqlTierStatus = 'PASSED' } else { $sqlTierStatus = 'FAILED' }
}

Write-Host 'The verdict of the run.'

$verdict = 'PASSED'

if ($fastTierFailed -gt 0) {
    $verdict = 'FAILED'
}
elseif ($sqlTierStatus -ne 'PASSED') {
    $verdict = 'BLOCKED'
}

$verdict | Set-Content -Path (Join-Path $resultsFolder 'verdict.txt') -Encoding UTF8

Write-Host ("  The tier of the fast feedback : {0}" -f $(if ($fastTierFailed -eq 0) { 'PASSED' } else { 'FAILED' }))
Write-Host ("  The tier of SQL Server         : {0}" -f $sqlTierStatus)
Write-Host ("  The verdict of the run        : {0}" -f $verdict)
Write-Host ("  The reports are in            : {0}" -f $resultsFolder)

if ($verdict -ne 'PASSED') { exit 1 }

exit 0
