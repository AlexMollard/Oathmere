param([string]$StateDirectory = "$PSScriptRoot/.temp/oathmere-host/runtime")
$ErrorActionPreference = 'Stop'
& python "$PSScriptRoot/tools/host_world.py" stop --state-dir $StateDirectory
if ($LASTEXITCODE -ne 0) { throw 'Oathmere stop failed; no unrelated process was signalled.' }
