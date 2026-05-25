# EduKitob - Docker Deploy skripti
param(
    [switch]$Build,
    [switch]$Start,
    [switch]$Stop,
    [switch]$Logs,
    [switch]$Restart,
    [switch]$Clean,
    [switch]$Status,
    [switch]$Migrate,
    [switch]$SetWebhook
)

$ErrorActionPreference = "Stop"

if ($Build) {
    Write-Host "🔨 Docker image quryapman..." -ForegroundColor Cyan
    docker-compose build
}

if ($Start) {
    Write-Host "🚀 Container'larni ishga tushiryapman..." -ForegroundColor Green
    docker-compose up -d
    Write-Host "✅ Tayyor! API: http://localhost:8080/swagger" -ForegroundColor Green
}

if ($Stop) {
    Write-Host "⏹ To'xtatyapman..." -ForegroundColor Yellow
    docker-compose stop
}

if ($Restart) {
    Write-Host "🔄 Qayta ishga tushiryapman..." -ForegroundColor Cyan
    docker-compose restart edukitob-api
}

if ($Logs) {
    docker-compose logs -f --tail=100 edukitob-api
}

if ($Status) {
    docker-compose ps
}

if ($Clean) {
    Write-Host "🗑 Hammasini o'chiryapman (volumes ham)..." -ForegroundColor Red
    docker-compose down -v
}

if ($Migrate) {
    Write-Host "📋 Migration ishga tushiryapman..." -ForegroundColor Cyan
    docker-compose exec edukitob-api dotnet ef database update
}

if ($SetWebhook) {
    $token = "8676848276:AAGD5cOIskqDKfiDUqDnul6u7welCgW1oUY"
    $secret = "edukitob-webhook-secret-2025"
    $url = Read-Host "Server URL (masalan: https://api.edukitob.uz)"
    $webhookUrl = "$url/api/telegram/webhook/$secret"

    Write-Host "🤖 Webhook o'rnatyapman: $webhookUrl" -ForegroundColor Cyan
    $response = Invoke-RestMethod -Uri "https://api.telegram.org/bot$token/setWebhook?url=$webhookUrl"
    $response | ConvertTo-Json
}

if (-not ($Build -or $Start -or $Stop -or $Restart -or $Logs -or $Status -or $Clean -or $Migrate -or $SetWebhook)) {
    Write-Host @"
EduKitob Deploy Tool

Foydalanish:
  .\deploy.ps1 -Build       # Docker image qurish
  .\deploy.ps1 -Start       # API + DB ishga tushirish
  .\deploy.ps1 -Stop        # To'xtatish
  .\deploy.ps1 -Restart     # Faqat API restart
  .\deploy.ps1 -Logs        # Loglarni ko'rish
  .\deploy.ps1 -Status      # Container'lar holati
  .\deploy.ps1 -Clean       # Hammasini o'chirish (DB ham!)
  .\deploy.ps1 -Migrate     # Migration ishga tushirish
  .\deploy.ps1 -SetWebhook  # Telegram webhook o'rnatish

Tipik ish jarayoni:
  .\deploy.ps1 -Build
  .\deploy.ps1 -Start
  .\deploy.ps1 -Logs
"@ -ForegroundColor Yellow
}
