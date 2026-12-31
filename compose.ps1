param([ValidateSet("up","down","check","ps")]${Action}="up")
$ErrorActionPreference="Stop"
. "$PSScriptRoot\server\dev.ps1" web-env
Set-Location (Split-Path $PSCommandPath)
$env:CARS_OWNER=Get-LocalSecret compose-owner
$env:CARS_SERVICE=Get-LocalSecret compose-db
$env:CARS_AUDIT=Get-LocalSecret compose-audit
$env:CARS_JWT=Get-LocalSecret compose-jwt
$env:CARS_FIXTURE=$env:Seed__Password
switch ($Action) {
  up {docker compose up -d --build}
  down {docker compose down}
  check {docker compose config --quiet}
  ps {docker compose ps}
}
if ($LASTEXITCODE) {throw "Compose command failed"}