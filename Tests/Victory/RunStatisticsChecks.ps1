$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$base = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Temp/opencode'
if (!(Test-Path -LiteralPath $base)) { $base = [System.IO.Path]::GetTempPath() }
$temporary = Join-Path $base ('DarkVoidVictory-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temporary | Out-Null
$dotnet = (Get-Command dotnet -ErrorAction Stop).Source
$dotnetRoot = Split-Path $dotnet
$sdk = Get-ChildItem (Join-Path $dotnetRoot 'sdk') -Directory | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
$referencePack = Get-ChildItem (Join-Path $dotnetRoot 'packs/Microsoft.NETCore.App.Ref') -Directory | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
$referenceDirectory = Get-ChildItem (Join-Path $referencePack.FullName 'ref') -Directory | Select-Object -First 1
$runtime = & $dotnet --list-runtimes | Where-Object { $_ -match '^Microsoft.NETCore.App ' } | Select-Object -Last 1
$runtimeVersion = ($runtime -split ' ')[1]
$output = Join-Path $temporary 'StatisticsChecks.dll'
$arguments = @('/nologo', '/target:exe', ('/out:"' + $output + '"'))
$arguments += Get-ChildItem $referenceDirectory.FullName -Filter '*.dll' | ForEach-Object { '/r:"' + $_.FullName + '"' }
$arguments += ('"' + (Join-Path $repo 'Assets/Game/Scripts/Core/LevelRunStatistics.cs') + '"')
$arguments += ('"' + (Join-Path $repo 'Assets/Game/Scripts/Core/GameEvents.cs') + '"')
$arguments += ('"' + (Join-Path $PSScriptRoot 'StatisticsChecks.cs') + '"')
$response = Join-Path $temporary 'checks.rsp'
[System.IO.File]::WriteAllLines($response, $arguments)
& $dotnet (Join-Path $sdk.FullName 'Roslyn/bincore/csc.dll') "@$response"
if ($LASTEXITCODE -ne 0) { throw 'Statistics checks did not compile.' }
@{ runtimeOptions = @{ tfm = $referenceDirectory.Name; framework = @{ name = 'Microsoft.NETCore.App'; version = $runtimeVersion } } } |
    ConvertTo-Json -Depth 5 | Set-Content (Join-Path $temporary 'StatisticsChecks.runtimeconfig.json') -Encoding UTF8
& $dotnet $output
if ($LASTEXITCODE -ne 0) { throw 'Statistics checks failed.' }
Write-Output "Only isolated C# checks executed. Temporary outputs: $temporary"
