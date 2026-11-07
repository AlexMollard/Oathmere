param(
    [string]$WebRoot = "$PSScriptRoot/game/Builds/Web/Oathmere",
    [string]$EngineDirectory = "$PSScriptRoot/engine/AetherCore",
    [Alias('BuildRoot')][string]$EngineBuild = '',
    [string]$ServerBuild = "$PSScriptRoot/out/server-win",
    [string]$Configuration = 'Release',
    [string]$GatewayConfiguration = 'Debug',
    [string]$ServerPath = '',
    [string]$GatewayPath = '',
    [string]$DataDirectory = "$PSScriptRoot/.temp/oathmere-host/data",
    [string]$StateDirectory = "$PSScriptRoot/.temp/oathmere-host/runtime",
    [string]$LogDirectory = "$PSScriptRoot/logs/oathmere/selfhost",
    [string]$Bind = '127.0.0.1',
    [string]$PublicHost = '',
    [string]$PublicWebUrl = '',
    [string]$PublicGatewayUrl = '',
    [string]$Origins = '',
    [string]$GatewayToken = 'oathmere-local',
    [int]$ServerPort = 27056,
    [int]$GatewayPort = 8789,
    [int]$WebPort = 18991,
    [switch]$AllowLan
)
$ErrorActionPreference = 'Stop'
$arguments = @('start', '--web-root', $WebRoot, '--engine-dir', $EngineDirectory, '--server-build', $ServerBuild, '--config', $Configuration, '--gateway-config', $GatewayConfiguration,
    '--data-dir', $DataDirectory, '--state-dir', $StateDirectory, '--log-dir', $LogDirectory,
    '--bind', $Bind, '--gateway-token', $GatewayToken, '--server-port', $ServerPort, '--gateway-port', $GatewayPort, '--web-port', $WebPort)
if ($ServerPath) { $arguments += @('--server', $ServerPath) }
if ($EngineBuild) { $arguments += @('--engine-build', $EngineBuild) }
if ($GatewayPath) { $arguments += @('--gateway', $GatewayPath) }
if ($PublicHost) { $arguments += @('--public-host', $PublicHost) }
if ($PublicWebUrl) { $arguments += @('--public-web-url', $PublicWebUrl) }
if ($PublicGatewayUrl) { $arguments += @('--public-gateway-url', $PublicGatewayUrl) }
if ($Origins) { $arguments += @('--origins', $Origins) }
if ($AllowLan) { $arguments += '--allow-lan' }
& python "$PSScriptRoot/tools/host_world.py" @arguments
if ($LASTEXITCODE -ne 0) { throw 'Oathmere did not start; see the reported prerequisites or log.' }
