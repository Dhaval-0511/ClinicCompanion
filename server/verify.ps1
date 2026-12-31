# Run the isolated test suite and fail if any documented operation lacks a successful request.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/dev.ps1" start
$env:CARS_TEST_REPORT = Join-Path "$PWD/.local/reports" ([guid]::NewGuid().ToString())
[IO.Directory]::CreateDirectory($env:CARS_TEST_REPORT) | Out-Null
try {
    dotnet test Clinic.slnx --no-restore -c Release -m:1 -p:UseSharedCompilation=false --collect:"XPlat Code Coverage" --settings coverage.runsettings --results-directory $env:CARS_TEST_REPORT
    Assert-Exit
    $expected = Get-Content "$env:CARS_TEST_REPORT/expected.txt" | Sort-Object -Unique
    $covered = Get-Content "$env:CARS_TEST_REPORT/covered.txt" | Sort-Object -Unique
    $missing = @($expected | Where-Object { $covered -notcontains $_ })
    if ($missing.Count) { throw ("No 2xx exercise for: " + ($missing -join ', ')) }
    Write-Host "Successful HTTP checks for all $($expected.Count) documented operations."
} finally {
    Remove-Item Env:CARS_TEST_REPORT
}