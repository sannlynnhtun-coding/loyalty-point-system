$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$apiPort = 11200
$appPort = 11300

foreach ($port in @($apiPort, $appPort)) {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $port)
    try {
        $listener.Start()
    }
    finally {
        $listener.Stop()
    }
}

$apiProject = Join-Path $root 'LoyaltySystem.Api/LoyaltySystem.Api.csproj'
$runtime = dotnet msbuild $apiProject -getProperty:NETCoreSdkPortableRuntimeIdentifier
if ($LASTEXITCODE -ne 0 -or !$runtime) {
    throw 'Could not determine the .NET runtime identifier.'
}

foreach ($project in @($apiProject, (Join-Path $root 'LoyaltySystem.App/LoyaltySystem.App.csproj'))) {
    dotnet build $project --nologo --runtime $runtime --no-self-contained -p:BuildTailwindCss=false
    if ($LASTEXITCODE -ne 0) { throw 'The demo build failed.' }
}

$api = Start-Process dotnet -PassThru -NoNewWindow -WorkingDirectory (Join-Path $root 'LoyaltySystem.Api') -ArgumentList @(
    "bin/Debug/net8.0/$runtime/LoyaltySystem.Api.dll", '--environment', 'Development', '--urls', "http://127.0.0.1:$apiPort",
    '--Stage=dev', '--Database:Provider=Turso', '--ConnectionStrings:DefaultConnection=',
    '--Logging:LogLevel:Microsoft.EntityFrameworkCore.Database.Command=Warning'
)

try {
    $ready = $false
    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        $api.Refresh()
        if ($api.HasExited) {
            throw "The demo API exited with code $($api.ExitCode)."
        }

        try {
            $response = Invoke-WebRequest "http://127.0.0.1:$apiPort/swagger/v1/swagger.json" -UseBasicParsing -TimeoutSec 1
            $ready = $response.StatusCode -eq 200
        }
        catch {
            Start-Sleep -Seconds 1
        }

        if ($ready) { break }
    }
    if (!$ready) { throw 'The demo API did not become ready.' }

    Write-Host "Open http://127.0.0.1:$appPort and sign in as loyalty_admin with password Admin@12345!"
    Push-Location (Join-Path $root 'LoyaltySystem.App')
    try {
        dotnet "bin/Debug/net8.0/$runtime/LoyaltySystem.App.dll" --environment Development --urls "http://127.0.0.1:$appPort" --Stage dev --ApiBaseAddress "http://127.0.0.1:$apiPort/"
    }
    finally {
        Pop-Location
    }
    if ($LASTEXITCODE -ne 0) { throw "The demo portal exited with code $LASTEXITCODE." }
}
finally {
    if (!$api.HasExited) { Stop-Process -InputObject $api }
    $api.Dispose()
}
