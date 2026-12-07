# Concurrency experiment: many customers claim a promotion at the same time through nginx.
# Needs the Docker stack and the API copies to be running. Changes only the Promotions tables.
# Usage: powershell -ExecutionPolicy Bypass -File docs/experiments/promotion-race.ps1 [-Requests 28]
param(
    [int]$Requests = 28,   # nginx weights 10:18 split 28 requests into 10 + 18
    [string]$Code = 'TET2027',
    [string]$BaseUrl = 'http://localhost:8080'
)

# SQL goes in through stdin, so no quoting is lost between PowerShell, Docker and the shell.
function Invoke-DevSql([string]$Sql) {
    $Sql | docker exec -i train_mysql sh -c 'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysql -uroot -t 0test1'
}

# Start from a clean state.
Invoke-DevSql "DELETE FROM PromotionClaims; UPDATE Promotions SET RemainingQuantity = TotalQuantity;"

# All requests at once (nginx accepts up to 41 at once on /api/, so stay at or below that).
# The [1-N] query string only makes curl send N requests.
Write-Host "`nSending $Requests claims at the same time. HTTP status codes:"
curl.exe -s --parallel --parallel-immediate --parallel-max $Requests -o NUL -w "%{http_code}\n" `
    -X POST -H "X-Customer-Id: 1" "$BaseUrl/api/promotions/$Code/claims?n=[1-$Requests]" 2>$null |
    Group-Object | ForEach-Object { Write-Host ("  {0} x {1}" -f $_.Name, $_.Count) }

Write-Host "`nResult (correct: claims <= total, and claims + remaining = total):"
Invoke-DevSql "SELECT p.TotalQuantity AS total, p.RemainingQuantity AS remaining, COUNT(c.Id) AS claims, COUNT(c.Id) + p.RemainingQuantity AS claims_plus_remaining FROM Promotions p LEFT JOIN PromotionClaims c ON c.PromotionId = p.Id WHERE p.Code = '$Code' GROUP BY p.Id;"

Write-Host "`nClaims per API copy:"
Invoke-DevSql "SELECT ServedBy, COUNT(*) AS claims FROM PromotionClaims GROUP BY ServedBy ORDER BY ServedBy;"
