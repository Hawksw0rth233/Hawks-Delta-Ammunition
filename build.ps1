$ErrorActionPreference = "Stop"
if (-not $env:SPTRoot) { throw "Set SPTRoot to your SPT 4.1.6 directory." }

foreach ($project in "Client", "Server", "Fika") {
    dotnet build (Join-Path $PSScriptRoot $project) -c Release
    if ($LASTEXITCODE) { throw "$project build failed." }
}
