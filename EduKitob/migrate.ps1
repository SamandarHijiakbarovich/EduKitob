# EduKitob - Migration va Ishga tushirish skripti
param(
    [string]$MigrationName = "InitialCreate",
    [switch]$AddMigration,
    [switch]$UpdateDatabase,
    [switch]$Run
)

$infraProject = "src/EduKitob.Infrastructure/EduKitob.Infrastructure.csproj"
$apiProject = "src/EduKitob.Api/EduKitob.Api.csproj"

if ($AddMigration) {
    Write-Host "Migration yaratilmoqda: $MigrationName" -ForegroundColor Cyan
    dotnet ef migrations add $MigrationName --project $infraProject --startup-project $apiProject
}

if ($UpdateDatabase) {
    Write-Host "Ma'lumotlar bazasi yangilanmoqda..." -ForegroundColor Cyan
    dotnet ef database update --project $infraProject --startup-project $apiProject
}

if ($Run) {
    Write-Host "API ishga tushirilmoqda..." -ForegroundColor Green
    Set-Location "src/EduKitob.Api"
    dotnet run
}

if (-not $AddMigration -and -not $UpdateDatabase -and -not $Run) {
    Write-Host "EduKitob Migration Tool" -ForegroundColor Yellow
    Write-Host "Foydalanish:" -ForegroundColor White
    Write-Host "  .\migrate.ps1 -AddMigration -MigrationName 'InitialCreate'  # Migration yaratish"
    Write-Host "  .\migrate.ps1 -UpdateDatabase                                 # DB yangilash"
    Write-Host "  .\migrate.ps1 -Run                                            # API ishga tushirish"
}
