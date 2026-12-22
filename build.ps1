param([ValidateSet('ARM64','x64','x86')][string]$Platform = 'ARM64')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    $vs = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.ComponentGroup.UWP.BuildTools -property installationPath
    if (!$vs) { throw 'Install Visual Studio 2022 Build Tools with Microsoft.VisualStudio.Workload.UniversalBuildTools.' }
    $msbuild = Join-Path $vs 'MSBuild\Current\Bin\MSBuild.exe'
    & $msbuild GuitarCoach.csproj /restore /m /nologo /v:minimal "/p:Platform=$Platform" /p:Configuration=Debug /p:GenerateAppxPackageOnBuild=true
    if ($LASTEXITCODE -ne 0) { throw 'UWP build failed.' }
    if (Test-Path 'tests\CoreTests.csproj') {
        dotnet run --project tests\CoreTests.csproj --configuration Release
        if ($LASTEXITCODE -ne 0) { throw 'Core tests failed.' }
    }
} finally { Pop-Location }
