[CmdletBinding(PositionalBinding = $false)]
param(
    [Alias("c")]
    [string] $Configuration = $(if ($env:CONFIGURATION) { $env:CONFIGURATION } else { "Release" }),

    [switch] $NoRestore,
    [switch] $DryRun,
    [switch] $List,
    [switch] $Help,

    [Parameter(Position = 0, ValueFromRemainingArguments = $true)]
    [string[]] $Targets
)

$ErrorActionPreference = "Stop"
$repositoryRoot = Split-Path -Parent $PSScriptRoot

# PowerShell variables. You can set these here, or set environment variables before running.
# Example:
#   $env:PUBLISH_PASSWORD = "your-password"
#   $env:PUBLISH_USERNAME = "Administrator"
$PublishPassword = $env:PUBLISH_PASSWORD
$PublishUsername = if ($env:PUBLISH_USERNAME) { $env:PUBLISH_USERNAME } else { "Administrator" }

$PublishProfiles = @(
    [pscustomobject]@{
        Name = "app"
        Project = "LoyaltySystem.App/LoyaltySystem.App.csproj"
        Profile = "IISProfile"
        Description = "Loyalty System web app"
    },
    [pscustomobject]@{
        Name = "api"
        Project = "LoyaltySystem.Api/LoyaltySystem.Api.csproj"
        Profile = "IISProfile"
        Description = "Loyalty System API"
    }
)

function Show-Usage {
    $scriptName = "scripts\deploy.ps1"

    Write-Host "Usage:"
    Write-Host "  .\$scriptName [options] [target...]"
    Write-Host ""
    Write-Host "Targets:"
    foreach ($item in $PublishProfiles) {
        Write-Host ("  {0,-10} {1} ({2} -> {3})" -f $item.Name, $item.Description, $item.Project, $item.Profile)
    }
    Write-Host ""
    Write-Host "Options:"
    Write-Host "  -Configuration NAME  Build configuration. Default: Release"
    Write-Host "  -NoRestore           Skip restore during publish."
    Write-Host "  -DryRun              Print publish commands without running them."
    Write-Host "  -List                List targets and exit."
    Write-Host "  -Help                Show this help."
    Write-Host ""
    Write-Host "Environment:"
    Write-Host "  `$env:CONFIGURATION = `"Debug`""
    Write-Host "  `$env:PUBLISH_PASSWORD = `"secret`""
    Write-Host "  `$env:PUBLISH_USERNAME = `"Administrator`""
    Write-Host ""
    Write-Host "Examples:"
    Write-Host "  .\$scriptName"
    Write-Host "  .\$scriptName app"
    Write-Host "  `$env:PUBLISH_PASSWORD = `"your-password`"; .\$scriptName api"
    Write-Host "  .\$scriptName all"
}

function Normalize-Target {
    param([string] $Target)

    switch ($Target) {
        "web" { "app"; break }
        default { $Target }
    }
}

function Test-TargetRequested {
    param([string] $Name)

    if (-not $Targets -or $Targets.Count -eq 0) {
        return $true
    }

    foreach ($target in $Targets) {
        $normalizedTarget = Normalize-Target $target
        if ($normalizedTarget -eq "all" -or $normalizedTarget -eq $Name) {
            return $true
        }
    }

    return $false
}

function Format-Command {
    param([string[]] $CommandParts)

    $displayParts = foreach ($part in $CommandParts) {
        if ($part -like "-p:Password=*") {
            "-p:Password=******"
        }
        elseif ($part -match "\s") {
            '"' + ($part -replace '"', '\"') + '"'
        }
        else {
            $part
        }
    }

    $displayParts -join " "
}

function Wait-BeforeExit {
    Write-Host ""
    [void](Read-Host "Press Enter to close")
}

$finishedProfiles = @()
$scriptFailed = $false

try {
if ($Help) {
    Show-Usage
    return
}

if ($List) {
    foreach ($item in $PublishProfiles) {
        Write-Host ("{0,-10} {1} ({2} -> {3})" -f $item.Name, $item.Description, $item.Project, $item.Profile)
    }
    return
}

$selectedProfiles = @($PublishProfiles | Where-Object { Test-TargetRequested $_.Name })
if ($selectedProfiles.Count -eq 0) {
    throw "No matching publish targets. Run .\scripts\deploy.ps1 -List to see valid targets."
}

$extraMsBuildArgs = @()
if ($PublishPassword) {
    $extraMsBuildArgs += "-p:Password=$PublishPassword"
}
if ($PublishUsername) {
    $extraMsBuildArgs += "-p:UserName=$PublishUsername"
}

Write-Host ("Publishing {0} target(s) with configuration {1}." -f $selectedProfiles.Count, $Configuration)

foreach ($item in $selectedProfiles) {
    $projectPath = Join-Path $repositoryRoot $item.Project
    if (-not (Test-Path -LiteralPath $projectPath)) {
        throw "Project file not found: $($item.Project)"
    }

    $command = @(
        "dotnet",
        "publish",
        $projectPath,
        "--configuration",
        $Configuration,
        "-p:PublishProfile=$($item.Profile)"
    )

    if ($NoRestore) {
        $command += "--no-restore"
    }

    $command += $extraMsBuildArgs

    Write-Host ""
    Write-Host ("[{0}] {1}" -f $item.Name, $item.Description)
    Write-Host (Format-Command $command)

    if (-not $DryRun) {
        $program = $command[0]
        $arguments = $command[1..($command.Count - 1)]
        & $program @arguments
        if ($LASTEXITCODE -ne 0) {
            throw "Publish failed for $($item.Name) with exit code $LASTEXITCODE."
        }

        $finishedProfiles += $item
        Write-Host ("[{0}] Finished." -f $item.Name) -ForegroundColor Green
    }
}

Write-Host ""
Write-Host "Publish command sequence complete."
}
catch {
    $scriptFailed = $true
    Write-Host ""
    Write-Host ("Deploy failed: {0}" -f $_.Exception.Message) -ForegroundColor Red
}
finally {
    if ($finishedProfiles.Count -gt 0) {
        Write-Host ""
        Write-Host "Finished deploys:"
        foreach ($item in $finishedProfiles) {
            Write-Host ("  {0,-10} {1} ({2})" -f $item.Name, $item.Description, $item.Profile)
        }
    }

    Wait-BeforeExit
}

if ($scriptFailed) {
    exit 1
}
