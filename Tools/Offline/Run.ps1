# Runs the EditMode tests, or the power importer, without the Unity editor: for when the project is open in Unity and
# batch mode can't start. Uses the editor's own compiler and Mono. From the project root:
#   pwsh Tools/Offline/Run.ps1 tests [filter]
#   pwsh Tools/Offline/Run.ps1 import
# The runner is minimal ([Test], [TestCase], [SetUp], [TearDown]); TestContext output and ScaffoldTests' assembly-name
# check don't work outside Unity. Unity's own test run stays the reference.
param([Parameter(Mandatory)][ValidateSet('tests', 'import')][string]$What, [string]$Filter)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$ed = 'D:\Program Files\Unity Editor\6000.7.0f1\Editor\Data'
$api = "$ed\MonoBleedingEdge\lib\mono\4.7.1-api"
$out = Join-Path $root 'Logs\Offline'
New-Item -ItemType Directory -Force $out | Out-Null
$nunit = Get-ChildItem "$root\Library\PackageCache" -Recurse -Filter nunit.framework.dll | Where-Object FullName -match 'net472' | Select-Object -First 1
$json = Get-ChildItem "$root\Library\PackageCache" -Recurse -Filter Newtonsoft.Json.dll | Where-Object FullName -notmatch 'AOT' | Select-Object -First 1
Copy-Item $nunit.FullName, $json.FullName $out -Force
$src = @(Get-ChildItem "$root\Assets\Scripts\Core" -Recurse -Filter *.cs) + @(Get-Item "$root\Assets\Scripts\Data\ContentWriter.cs", "$root\Assets\Scripts\Data\ContentLoader.cs", "$root\Assets\Scripts\Data\GameSaveFile.cs", "$PSScriptRoot\UnityStub.cs")
if ($What -eq 'tests') { $src += @(Get-ChildItem "$root\Assets\Tests\EditMode" -Filter *.cs) + @(Get-Item "$PSScriptRoot\TestRunner.cs") }
else { $src += @(Get-Item "$PSScriptRoot\PowerImport.cs") }
$exe = Join-Path $out "$What.exe"
$rsp = @('-nologo', '-target:exe', '-nostdlib', '-langversion:9.0', '-nowarn:1591,0618', "-out:`"$exe`"") +
    (@('mscorlib', 'System', 'System.Core', 'Facades\netstandard', 'System.Runtime.Serialization', 'System.Xml', 'System.Numerics') | ForEach-Object { "-r:`"$api\$_.dll`"" }) +
    @("-r:`"$out\Newtonsoft.Json.dll`"", "-r:`"$out\nunit.framework.dll`"") + ($src | ForEach-Object { "`"$($_.FullName)`"" })
Set-Content "$out\$What.rsp" $rsp
& "$ed\DotNetSdk\dotnet.exe" (Get-ChildItem "$ed\DotNetSdk\sdk" -Directory | Select-Object -First 1 | ForEach-Object { "$($_.FullName)\Roslyn\bincore\csc.dll" }) "@$out\$What.rsp"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Push-Location $root
try { & "$ed\MonoBleedingEdge\bin\mono.exe" $exe $root $Filter } finally { Pop-Location }
exit $LASTEXITCODE
