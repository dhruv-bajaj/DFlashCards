param([string]$Compiler="ISCC.exe",[switch]$Offline)
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$payload=Join-Path $PSScriptRoot ("bin\publish-"+[Guid]::NewGuid().ToString("N"))
$version=([xml](Get-Content DFlashCards.csproj -Raw)).Project.PropertyGroup.Version
$flags=@()
if($Offline){$flags+="--no-restore"}
dotnet publish DFlashCards.csproj -c Release -r win-x64 --self-contained true -o $payload @flags
if($LASTEXITCODE){throw "Publish failed"}
dotnet "$payload\DFlashCards.dll" --test
if($LASTEXITCODE){throw "Tests failed"}
$unexpected=Get-ChildItem $payload -File -Recurse | Where-Object {
    $_.Extension -ne ".dll" -and $_.Name -notin @("DFlashCards.exe","DFlashCards.deps.json","DFlashCards.runtimeconfig.json","createdump.exe")
}
if($unexpected){throw ("Unexpected payload files: "+($unexpected.Name -join ", "))}
& $Compiler /Qp "/DAppVersion=$version" "/DPayload=$payload" Setup.iss
if($LASTEXITCODE){throw "Installer build failed"}
Get-FileHash releases\DFlashCards-Setup.exe
