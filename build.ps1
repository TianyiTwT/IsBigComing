param([switch]$TestBuild)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$vs=& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
$vc=(Get-ChildItem "$vs\VC\Tools\MSVC" -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
$kits=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows Kits\Installed Roots').KitsRoot10
$sdk=(Get-ChildItem "$kits\Lib" -Directory | Sort-Object Name -Descending | Where-Object {Test-Path "$($_.FullName)\um\x64\kernel32.lib"} | Select-Object -First 1).Name
$il="$env:USERPROFILE\.nuget\packages\runtime.win-x64.microsoft.dotnet.ilcompiler\10.0.14\tools\ilc.exe"
$csc=(Get-ChildItem "$env:ProgramFiles\dotnet\sdk\10.*\Roslyn\bincore\csc.dll" | Sort-Object FullName -Descending | Select-Object -First 1).FullName
if (!(Test-Path $il)) {
    dotnet restore Restore.csproj --packages "$env:USERPROFILE\.nuget\packages"
    if ($LASTEXITCODE -or !(Test-Path $il)) { throw 'Missing ILCompiler 10.0.14' }
}
New-Item -ItemType Directory -Force bin | Out-Null
$def=if($TestBuild){'/define:TEST'}else{'/define:RELEASE'}
dotnet $csc /runtimemetadataversion:v4.0.30319 /noconfig /nostdlib /nologo /unsafe /optimize /target:library /out:bin/Tiny.dll $def *.cs
if($LASTEXITCODE){throw 'csc'}
$libs='kernel32','user32','gdi32','shell32','winhttp'
$direct=$libs | ForEach-Object {"--directpinvoke:$_"}
& $il bin/Tiny.dll -o bin/Tiny.obj --systemmodule:Tiny --targetos:windows --targetarch:x64 --Os --noscan --reflectiondata:none --nativelib --directpinvoke:vcruntime --export-unmanaged-entrypoints $direct
if($LASTEXITCODE){throw 'ilc'}
& "$kits\bin\$sdk\x64\rc.exe" /nologo /fobin/app.res app.rc
if($LASTEXITCODE){throw 'rc'}
$imports=$libs | ForEach-Object {"$_.lib"}
& "$vc\bin\Hostx64\x64\link.exe" /nologo /manifest:no /nodefaultlib bin/app.res /entry:Start /alternatename:RhpPInvoke=Tiny_App__Empty /alternatename:RhpPInvokeReturn=Tiny_App__Empty /alternatename:RhpReversePInvoke=Tiny_App__Empty /alternatename:RhpReversePInvokeReturn=Tiny_App__Empty /subsystem:windows /opt:ref,icf /incremental:no /out:bin/Whale.exe /merge:.managedcode=.text "/libpath:$kits\Lib\$sdk\um\x64" bin/Tiny.obj $imports "$vc\lib\x64\libcmt.lib"
if($LASTEXITCODE){throw 'link'}
$size=(Get-Item bin/Whale.exe).Length
if($size -gt 102400){throw 'Exceeded 100 KiB'}
Write-Output "Whale.exe  $size bytes"