param(
    [ValidateSet("4", "5")]
    [string]$SptMajor = "4"
)

$ErrorActionPreference = "Stop"
if (-not $env:SPTRoot) { throw "Set SPTRoot to the matching SPT game directory." }

$source = if ($SptMajor -eq "5") { Join-Path $PSScriptRoot "SPT5" } else { $PSScriptRoot }
foreach ($project in "Client", "Server", "Fika") {
    dotnet build (Join-Path $source $project) -c Release
    if ($LASTEXITCODE) { throw "$project build failed." }
}
