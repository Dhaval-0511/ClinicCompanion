param([ValidateSet('start','test','stop','run','build','env','stop-dev','web-env')]$Task='test')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$env:DOTNET_CLI_HOME="$PWD\.local"; $env:NUGET_PACKAGES="$PWD\.local\packages"; $env:DOTNET_CLI_TELEMETRY_OPTOUT='1'; $env:DOTNET_NOLOGO='1'; $env:DOTNET_PROCESSOR_COUNT='2'; $env:DOTNET_GCConserveMemory='9'; $env:MSBUILDDISABLENODEREUSE='1'; $env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false';
$local="$PSScriptRoot\.local"
$db="$local\pgdata"
$port=55489
if ($Task -in 'run','web-env','stop-dev') {
  $port=55490
  $db="$local\development"
  if ($Task -eq 'stop-dev') {$Task='stop'}
}
function Assert-Exit { if ($LASTEXITCODE -ne 0) {throw "Command failed with status $LASTEXITCODE"} }
function Get-LocalSecret([string]$name) {
  $file="$local\$name"
  if (!(Test-Path $file)) {
    $bytes=New-Object byte[] 48
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    [IO.File]::WriteAllText($file,[Convert]::ToBase64String($bytes))
  }
  [IO.File]::ReadAllText($file)
}
[IO.Directory]::CreateDirectory($local) | Out-Null
if ($Task -notin 'env','stop','web-env' -and !(Test-Path "$local\packages\npgsql")){ dotnet restore Clinic.slnx --locked-mode; Assert-Exit }
if ($Task -eq 'build') {dotnet build Clinic.slnx --no-restore; Assert-Exit; return}
if ($Task -eq 'stop') {pg_ctl -D $db stop -m fast; Assert-Exit; return}
$pw=Get-LocalSecret pgpass
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Jwt__Key=Get-LocalSecret jwt
$env:ConnectionStrings__Default="Host=127.0.0.1;Port=$port;Database=postgres;Username=cars_dev;Password=$pw;SSL Mode=Disable"
$env:Storage__Root="$local\files"
$env:Mail__Pickup="$local\mail"
$env:ASPNETCORE_URLS="http://127.0.0.1:5188"
$env:Clinic__Origin='http://127.0.0.1:5173'
if($port -eq 55490){
  $env:Seed__AdminEmail="admin@example.test"
  $env:Seed__Password="Dev!2a"+(Get-LocalSecret seed)
  $env:Seed__Fixtures="true"
  $env:Storage__Root="$local\development-files"
  $env:Mail__Pickup="$local\development-mail"
}
if ($Task -in 'env','web-env') {return}
$env:PGPASSWORD=$pw
if (!(Test-Path "$db\PG_VERSION")) {
  initdb -D $db -U cars_dev -A scram-sha-256 --encoding=UTF8 --locale=C --pwfile="$local\pgpass"; Assert-Exit
}
pg_ctl status -D $db | Out-Null
if ($LASTEXITCODE -ne 0) {pg_ctl -D $db -l "$local\pg-$port.log" -o "-p $port -h 127.0.0.1 -c shared_buffers=24MB -c max_connections=30" -w start; Assert-Exit}
$pg=@('-X','-q','-h','127.0.0.1','-p',"$port",'-U','cars_dev','-d','postgres','-v','ON_ERROR_STOP=1')
$check=psql @pg -Atc "select to_regclass('clinic.appointments') is null"; Assert-Exit
if ($check -eq 't') {psql @pg -f database/deploy.sql; Assert-Exit}
Remove-Item Env:PGPASSWORD
if ($Task -eq 'run') {dotnet run --no-restore -p:UseSharedCompilation=false --project src/Clinic.Api; Assert-Exit}
if ($Task -eq 'test') {dotnet test Clinic.slnx --no-restore -m:1 -p:UseSharedCompilation=false; Assert-Exit}