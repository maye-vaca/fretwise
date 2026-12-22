param([ValidateSet('ARM64','x64','x86')][string]$Platform = 'ARM64')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $recipePath = "bin\$Platform\Debug\GuitarCoach.build.appxrecipe"
    if (!(Test-Path $recipePath)) { throw "Run .\build.ps1 -Platform $Platform first. Close Fretwise before rebuilding or deploying." }
    [xml]$recipe = Get-Content $recipePath
    $layout = $recipe.Project.ItemGroup.AppXManifest.Include | Where-Object { $_ } | Select-Object -First 1
    if (!$layout -or !(Test-Path $layout)) { throw 'The build recipe has no deployable manifest. Rebuild the app.' }
    $architecture = $Platform.ToLowerInvariant()
    $framework = Get-AppxPackage -Name 'Microsoft.NET.Native.Framework.Debug.2.2' |
        Where-Object { $_.Architecture.ToString() -ieq $architecture }
    if (!$framework) {
        $dependency = Get-ChildItem "AppPackages\GuitarCoach_1.0.0.0_${Platform}_Debug_Test\Dependencies\$architecture" -Filter 'Microsoft.NET.Native.Framework.Debug.2.2.appx' -ErrorAction Stop
        Add-AppxPackage -Path $dependency.FullName -ErrorAction Stop
    }
    Add-AppxPackage -Register $layout -ErrorAction Stop
    Write-Host 'Fretwise registered for the current Windows user. Launch Fretwise from Start.'
} finally { Pop-Location }
