$ErrorActionPreference = 'Stop'
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$repoRoot = Join-Path $PSScriptRoot '../..'
$containerName = 'loyalty-rbac-test-' + [Guid]::NewGuid().ToString('N')
$testPassword = [Guid]::NewGuid().ToString('N')
$previousPassword = $env:LOYALTY_RBAC_TEST_PASSWORD

try {
    docker run --detach --rm --name $containerName --publish '127.0.0.1::3306' `
        --env "MYSQL_ROOT_PASSWORD=$testPassword" --env 'MYSQL_ROOT_HOST=%' `
        --env 'MYSQL_DATABASE=rbac_test' mysql:8.0.44 | Out-Null

    if ($LASTEXITCODE -ne 0) {
        throw 'Could not start the isolated MySQL container.'
    }

    $deadline = [DateTime]::UtcNow.AddSeconds(90)
    do {
        docker exec --env "MYSQL_PWD=$testPassword" $containerName mysql --protocol=TCP `
            --user=root --database=rbac_test --execute='SELECT 1' *> $null

        if ($LASTEXITCODE -eq 0) {
            break
        }

        Start-Sleep -Seconds 1
    } while ([DateTime]::UtcNow -lt $deadline)

    if ($LASTEXITCODE -ne 0) {
        throw 'The isolated MySQL container did not become ready.'
    }

    $schema = Get-Content -Raw (Join-Path $repoRoot 'LoyaltySystem.Database/Sql/setup/LoyaltySystem.schema.mysql.sql')
    $schema = $schema.Replace('`loyalty_system`', '`rbac_test`')
    $migration = Get-Content -Raw (Join-Path $repoRoot 'LoyaltySystem.Database/Sql/20261004_dynamic_rbac.sql')
    ($schema + [Environment]::NewLine + $migration) |
        docker exec --interactive --env "MYSQL_PWD=$testPassword" $containerName mysql --user=root rbac_test

    if ($LASTEXITCODE -ne 0) {
        throw 'Could not initialize the isolated test schema.'
    }

    $binding = docker port $containerName '3306/tcp'
    if ($LASTEXITCODE -ne 0 -or $binding -notmatch '^127\.0\.0\.1:(\d+)$') {
        throw 'Could not determine the isolated MySQL port.'
    }

    $env:LOYALTY_RBAC_TEST_PASSWORD = $testPassword
    dotnet run --project (Join-Path $PSScriptRoot 'LoyaltySystem.MySqlIntegrationChecks.csproj') -- $Matches[1]

    if ($LASTEXITCODE -ne 0) {
        throw 'MySQL integration checks failed.'
    }
} finally {
    $env:LOYALTY_RBAC_TEST_PASSWORD = $previousPassword
    $testContainer = docker ps --quiet --filter "name=^${containerName}$"
    if ($testContainer) {
        docker stop $testContainer | Out-Null
    }
}
