param([string]$Game='C:\Program Files (x86)\Steam\steamapps\common\SpaceEngineers2\Game2',
 [string]$Pulsar=(Join-Path ([Environment]::GetFolderPath('Desktop')) 'Pulsar'),
 [string]$Compiler)
if (!$Compiler) {
    $sdk = dotnet --list-sdks | Where-Object { $_ -match '^10\.' } | Select-Object -Last 1
    if ($sdk -notmatch '^(\S+) \[(.+)\]') { throw 'Install the .NET 10 SDK or supply -Compiler with the path to csc.dll.' }
    $Compiler = Join-Path $Matches[2] "$($Matches[1])\Roslyn\bincore\csc.dll"
}
$ErrorActionPreference='Stop'
$runtime=(Get-ChildItem 'C:\Program Files\dotnet\shared\Microsoft.NETCore.App' -Directory | Where-Object Name -like '10.*' | Sort-Object {[version]$_.Name} -Descending | Select-Object -First 1).FullName
$refs=Get-ChildItem "$runtime\*.dll","$Game\Game2.*.dll","$Game\VRage.*.dll","$Game\Avalonia*.dll","$Pulsar\Libraries\Modern\0Harmony.dll" | Where-Object {try{[void][Reflection.AssemblyName]::GetAssemblyName($_.FullName); $true}catch{$false}} | ForEach-Object {'-r:"'+$_.FullName+'"'}
$out=Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force $out | Out-Null
$refs | Set-Content "$out\refs.rsp" -Encoding UTF8
$files=(Get-ChildItem "$PSScriptRoot\src\*.cs").FullName
dotnet $Compiler /nologo /target:library /optimize+ /nostdlib /nowarn:1701,1702 "/out:$out\HorizonsCompass.dll" "@$out\refs.rsp" $files
if($LASTEXITCODE){throw 'Compilation failed'}
dotnet $Compiler /nologo /target:exe /nostdlib "/out:$out\Tests.dll" "@$out\refs.rsp" "$PSScriptRoot\src\Navigation.cs" "$PSScriptRoot\Tests\Tests.cs"
if($LASTEXITCODE){throw 'Test compilation failed'}
'{"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}' | Set-Content "$out\Tests.runtimeconfig.json" -Encoding ASCII
dotnet "$out\Tests.dll"
if($LASTEXITCODE){throw 'Tests failed'}
dotnet $Compiler /nologo /target:library /nostdlib /nowarn:1701,1702 "/out:$out\HudTests.dll" "@$out\refs.rsp" $files "$PSScriptRoot\Tests\HudTests.cs" "$PSScriptRoot\Tests\ShortcutTests.cs"
if($LASTEXITCODE){throw 'HUD tests failed to compile'}
dotnet $Compiler /nologo /target:exe /nostdlib "/out:$out\Smoke.dll" "@$out\refs.rsp" "$PSScriptRoot\Tests\Smoke.cs"
if($LASTEXITCODE){throw 'Loader tests failed to compile'}
dotnet exec --runtimeconfig "$out\Tests.runtimeconfig.json" "$out\Smoke.dll" (Resolve-Path $Game).Path (Resolve-Path "$Pulsar\Libraries\Modern").Path
if($LASTEXITCODE){throw 'Integration tests failed'}
