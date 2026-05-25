$BASE = "http://localhost:5191"
$ErrorActionPreference = "Continue"
$script:passed = 0
$script:failed = 0
$script:results = @()

function Test-Endpoint($Name, $Block) {
    $idx = $script:passed + $script:failed + 1
    Write-Host ""
    Write-Host "[$idx] $Name" -ForegroundColor Cyan
    try {
        & $Block
        $script:passed++
        Write-Host "    PASS" -ForegroundColor Green
    } catch {
        $script:failed++
        Write-Host "    FAIL: $($_.Exception.Message)" -ForegroundColor Red
        $script:results += [pscustomobject]@{ Test = $Name; Error = $_.Exception.Message }
    }
}

Write-Host "================================================" -ForegroundColor Yellow
Write-Host " EduKitob Backend - FULL TEST" -ForegroundColor Yellow
Write-Host "================================================" -ForegroundColor Yellow

# HEALTH
Test-Endpoint "Health /api/health" {
    $r = Invoke-RestMethod "$BASE/api/health"
    if ($r.status -ne "healthy") { throw "status: $($r.status)" }
}

Test-Endpoint "Health /health (HC)" {
    $r = Invoke-RestMethod "$BASE/health"
    if ($r.status -ne "Healthy") { throw "status: $($r.status)" }
}

# AUTH
Test-Endpoint "Admin login" {
    $body = @{ phone = "+998901234567"; password = "Admin@123456" } | ConvertTo-Json
    $r = Invoke-RestMethod "$BASE/api/auth/login" -Method POST -Body $body -ContentType "application/json"
    if (-not $r.accessToken) { throw "no token" }
    $script:adminToken = $r.accessToken
}

Test-Endpoint "Wrong password returns 401" {
    try {
        $body = @{ phone = "+998901234567"; password = "wrong" } | ConvertTo-Json
        Invoke-RestMethod "$BASE/api/auth/login" -Method POST -Body $body -ContentType "application/json" -ErrorAction Stop
        throw "should fail"
    } catch [System.Net.WebException] { }
}

$script:randPhone = "+99890" + (Get-Random -Min 1000000 -Max 9999999)
Test-Endpoint "Register repetitor" {
    $body = @{ fullName = "Test User"; phone = $script:randPhone; password = "Test@12345" } | ConvertTo-Json
    $r = Invoke-RestMethod "$BASE/api/auth/register" -Method POST -Body $body -ContentType "application/json"
    if ($r.user.role -ne "Repetitor") { throw "role: $($r.user.role)" }
    $script:userToken = $r.accessToken
    $script:refreshToken = $r.refreshToken
}

Test-Endpoint "Duplicate phone fails" {
    try {
        $body = @{ fullName = "Dup"; phone = $script:randPhone; password = "Test@12345" } | ConvertTo-Json
        Invoke-RestMethod "$BASE/api/auth/register" -Method POST -Body $body -ContentType "application/json" -ErrorAction Stop
        throw "should fail"
    } catch [System.Net.WebException] { }
}

# PUBLIC
Test-Endpoint "GET /api/regions" {
    $r = Invoke-RestMethod "$BASE/api/regions"
    if ($r.Count -lt 10) { throw "count: $($r.Count)" }
}

Test-Endpoint "GET /api/categories" {
    $r = Invoke-RestMethod "$BASE/api/categories"
    if ($r.Count -lt 10) { throw "count: $($r.Count)" }
}

Test-Endpoint "GET /api/nashriyotlar" {
    $r = Invoke-RestMethod "$BASE/api/nashriyotlar"
    if ($r.Count -lt 2) { throw "count: $($r.Count)" }
}

Test-Endpoint "GET /api/books" {
    $r = Invoke-RestMethod "$BASE/api/books"
    if ($r.items.Count -eq 0) { throw "no books" }
    $script:firstBookId = $r.items[0].id
}

Test-Endpoint "GET /api/books pagination" {
    $r = Invoke-RestMethod "$BASE/api/books?pageSize=2&page=1"
    if ($r.items.Count -gt 2) { throw "count: $($r.items.Count)" }
}

Test-Endpoint "GET /api/books minPrice filter" {
    $r = Invoke-RestMethod "$BASE/api/books?minPrice=40000"
    $invalid = $r.items | Where-Object { $_.price -lt 40000 }
    if ($invalid) { throw "filter broken" }
}

Test-Endpoint "GET /api/books/search?q=DTM" {
    $r = Invoke-RestMethod "$BASE/api/books/search?q=DTM"
    if ($r.Count -eq 0) { throw "no DTM" }
}

Test-Endpoint "GET /api/books/featured" {
    $r = Invoke-RestMethod "$BASE/api/books/featured?count=5"
    if ($r.Count -eq 0) { throw "no featured" }
}

Test-Endpoint "GET /api/books/{id}" {
    $r = Invoke-RestMethod "$BASE/api/books/$($script:firstBookId)"
    if (-not $r.title) { throw "no book" }
}

Test-Endpoint "GET /api/books/00000... returns 404" {
    try {
        Invoke-RestMethod "$BASE/api/books/00000000-0000-0000-0000-000000000000" -ErrorAction Stop
        throw "no 404"
    } catch [System.Net.WebException] { }
}

# AUTHENTICATED USER
$script:H = @{ Authorization = "Bearer $($script:userToken)" }

Test-Endpoint "GET /api/users/me" {
    $r = Invoke-RestMethod "$BASE/api/users/me" -Headers $script:H
    if (-not $r.fullName) { throw "no profile" }
}

Test-Endpoint "Unauthorized returns 401" {
    try {
        Invoke-RestMethod "$BASE/api/users/me" -ErrorAction Stop
        throw "no 401"
    } catch [System.Net.WebException] { }
}

# CART
Test-Endpoint "POST /api/cart/add" {
    $body = @{ bookId = $script:firstBookId; quantity = 2 } | ConvertTo-Json
    Invoke-RestMethod "$BASE/api/cart/add" -Method POST -Body $body -ContentType "application/json" -Headers $script:H | Out-Null
}

Test-Endpoint "GET /api/cart" {
    $r = Invoke-RestMethod "$BASE/api/cart" -Headers $script:H
    if ($r.itemCount -ne 1) { throw "items: $($r.itemCount)" }
    if ($r.totalAmount -le 0) { throw "total: $($r.totalAmount)" }
}

# ORDERS
Test-Endpoint "POST /api/orders" {
    $body = @{
        items = @(@{ bookId = $script:firstBookId; quantity = 2 })
        deliveryAddress = "Toshkent shahri, Chilonzor 1-uy"
    } | ConvertTo-Json
    $r = Invoke-RestMethod "$BASE/api/orders" -Method POST -Body $body -ContentType "application/json" -Headers $script:H
    if (-not $r.orderNumber) { throw "no number" }
    $script:orderId = $r.id
    $script:orderNumber = $r.orderNumber
}

Test-Endpoint "GET /api/orders/my" {
    $r = Invoke-RestMethod "$BASE/api/orders/my" -Headers $script:H
    if ($r.items.Count -eq 0) { throw "no orders" }
}

Test-Endpoint "GET /api/orders/{id}" {
    $r = Invoke-RestMethod "$BASE/api/orders/$($script:orderId)" -Headers $script:H
    if ($r.orderNumber -ne $script:orderNumber) { throw "mismatch" }
}

Test-Endpoint "GET /api/orders/number/{n}" {
    $r = Invoke-RestMethod "$BASE/api/orders/number/$($script:orderNumber)" -Headers $script:H
    if ($r.id -ne $script:orderId) { throw "mismatch" }
}

# ADMIN
$script:AH = @{ Authorization = "Bearer $($script:adminToken)" }

Test-Endpoint "Admin: GET /api/orders (all)" {
    $r = Invoke-RestMethod "$BASE/api/orders" -Headers $script:AH
    if ($r.items.Count -eq 0) { throw "empty" }
}

Test-Endpoint "Admin: PUT /api/orders/{id}/status" {
    $body = @{ status = 2; comment = "test" } | ConvertTo-Json
    $r = Invoke-RestMethod "$BASE/api/orders/$($script:orderId)/status" -Method PUT -Body $body -ContentType "application/json" -Headers $script:AH
    if ($r.statusLabel -ne "Tasdiqlangan") { throw "status: $($r.statusLabel)" }
}

Test-Endpoint "User cannot view all orders (403)" {
    try {
        Invoke-RestMethod "$BASE/api/orders" -Headers $script:H -ErrorAction Stop
        throw "no 403"
    } catch [System.Net.WebException] { }
}

Test-Endpoint "Admin: GET /api/users" {
    $r = Invoke-RestMethod "$BASE/api/users?pageSize=20" -Headers $script:AH
    if ($r.items.Count -lt 2) { throw "count: $($r.items.Count)" }
}

# DASHBOARD
Test-Endpoint "Admin: dashboard/stats" {
    $r = Invoke-RestMethod "$BASE/api/dashboard/stats" -Headers $script:AH
    if ($null -eq $r.users.total) { throw "no stats" }
}

Test-Endpoint "Admin: dashboard/top-books" {
    Invoke-RestMethod "$BASE/api/dashboard/top-books?count=5" -Headers $script:AH | Out-Null
}

Test-Endpoint "Admin: dashboard/orders-by-region" {
    Invoke-RestMethod "$BASE/api/dashboard/orders-by-region" -Headers $script:AH | Out-Null
}

Test-Endpoint "Admin: dashboard/revenue-chart" {
    Invoke-RestMethod "$BASE/api/dashboard/revenue-chart" -Headers $script:AH | Out-Null
}

# REPORTS
Test-Endpoint "Excel orders report" {
    $f = "$env:TEMP\test_orders.xlsx"
    Invoke-WebRequest "$BASE/api/reports/orders/excel" -Headers $script:AH -OutFile $f
    if ((Get-Item $f).Length -lt 1000) { throw "too small" }
}

Test-Endpoint "Excel books stock" {
    $f = "$env:TEMP\test_books.xlsx"
    Invoke-WebRequest "$BASE/api/reports/books/stock-excel" -Headers $script:AH -OutFile $f
    if ((Get-Item $f).Length -lt 1000) { throw "too small" }
}

Test-Endpoint "Excel users" {
    $f = "$env:TEMP\test_users.xlsx"
    Invoke-WebRequest "$BASE/api/reports/users/excel" -Headers $script:AH -OutFile $f
    if ((Get-Item $f).Length -lt 1000) { throw "too small" }
}

# OTP
Test-Endpoint "POST /api/otp/send" {
    $body = @{ phone = "+998901234999" } | ConvertTo-Json
    $r = Invoke-RestMethod "$BASE/api/otp/send" -Method POST -Body $body -ContentType "application/json"
    if (-not $r.message) { throw "no msg" }
}

# REVIEWS
Test-Endpoint "GET reviews/book/{id}" {
    Invoke-RestMethod "$BASE/api/reviews/book/$($script:firstBookId)" | Out-Null
}

# BULK IMPORT TEMPLATE
Test-Endpoint "Bulk import template" {
    $f = "$env:TEMP\test_template.xlsx"
    Invoke-WebRequest "$BASE/api/bulkimport/books/template" -Headers $script:AH -OutFile $f
    if ((Get-Item $f).Length -lt 500) { throw "small" }
}

# PROFILE UPDATE
Test-Endpoint "PUT /api/users/me" {
    $body = @{ fullName = "Updated Name" } | ConvertTo-Json
    Invoke-RestMethod "$BASE/api/users/me" -Method PUT -Body $body -ContentType "application/json" -Headers $script:H | Out-Null
}

# CHANGE PASSWORD
Test-Endpoint "POST /api/auth/change-password" {
    $body = @{ oldPassword = "Test@12345"; newPassword = "NewPass@123" } | ConvertTo-Json
    Invoke-RestMethod "$BASE/api/auth/change-password" -Method POST -Body $body -ContentType "application/json" -Headers $script:H | Out-Null
}

# RE-LOGIN
Test-Endpoint "Login with new password" {
    $body = @{ phone = $script:randPhone; password = "NewPass@123" } | ConvertTo-Json
    $r = Invoke-RestMethod "$BASE/api/auth/login" -Method POST -Body $body -ContentType "application/json"
    $script:userToken = $r.accessToken
    $script:refreshToken = $r.refreshToken
    $script:H = @{ Authorization = "Bearer $($script:userToken)" }
}

# REFRESH
Test-Endpoint "POST /api/auth/refresh" {
    $body = @{ refreshToken = $script:refreshToken } | ConvertTo-Json
    $r = Invoke-RestMethod "$BASE/api/auth/refresh" -Method POST -Body $body -ContentType "application/json"
    if (-not $r.accessToken) { throw "no token" }
}

# CANCEL ORDER
Test-Endpoint "POST /api/orders/{id}/cancel" {
    $body = @{ reason = "test cancel" } | ConvertTo-Json
    Invoke-RestMethod "$BASE/api/orders/$($script:orderId)/cancel" -Method POST -Body $body -ContentType "application/json" -Headers $script:H | Out-Null
}

# LOGOUT
Test-Endpoint "POST /api/auth/logout" {
    Invoke-RestMethod "$BASE/api/auth/logout" -Method POST -Headers $script:H | Out-Null
}

# RESULTS
Write-Host ""
Write-Host "================================================" -ForegroundColor Yellow
Write-Host " RESULTS" -ForegroundColor Yellow
Write-Host "================================================" -ForegroundColor Yellow
Write-Host " PASSED: $($script:passed)" -ForegroundColor Green
Write-Host " FAILED: $($script:failed)" -ForegroundColor $(if ($script:failed -gt 0) { "Red" } else { "Green" })
$total = $script:passed + $script:failed
Write-Host " TOTAL:  $total" -ForegroundColor Cyan
$rate = if ($total -gt 0) { [math]::Round(($script:passed / $total) * 100, 1) } else { 0 }
Write-Host " RATE:   $rate%" -ForegroundColor Cyan
Write-Host "================================================" -ForegroundColor Yellow

if ($script:failed -gt 0) {
    Write-Host ""
    Write-Host "Failed tests:" -ForegroundColor Red
    $script:results | Format-Table -AutoSize
}
