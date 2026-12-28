$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
dotnet build "$root\CarnevalleNegocios.slnx"
if ($LASTEXITCODE) { exit $LASTEXITCODE }
Start-Process powershell -ArgumentList '-NoExit', '-Command', "dotnet run --project `"$root\src\Web`" --launch-profile http --no-build"
Set-Location "$root\src\Web\ClientApp"
npm install
if ($LASTEXITCODE) { exit $LASTEXITCODE }
$env:services__webapi__http__0 = 'http://localhost:5310'
npx ng serve --port 4310 --open
