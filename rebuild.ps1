Write-Host "===== Stop old containers =====" -ForegroundColor Yellow
docker-compose down

Write-Host "===== Rebuild Frontend =====" -ForegroundColor Cyan
docker-compose build --no-cache frontend
if ($LASTEXITCODE -ne 0) {
    Write-Host "Frontend build FAILED" -ForegroundColor Red
    exit 1
}

Write-Host "===== Rebuild Python Backend =====" -ForegroundColor Cyan
docker-compose build --no-cache backend
if ($LASTEXITCODE -ne 0) {
    Write-Host "Python Backend build FAILED" -ForegroundColor Red
    exit 1
}

Write-Host "===== Rebuild Agent Backend =====" -ForegroundColor Cyan
docker-compose build --no-cache spring-agent
if ($LASTEXITCODE -ne 0) {
    Write-Host "Agent Backend build FAILED" -ForegroundColor Red
    exit 1
}

Write-Host "===== Starting all services =====" -ForegroundColor Cyan
docker-compose up -d

Write-Host "===== Service Status =====" -ForegroundColor Yellow
docker-compose ps

Write-Host "===== URLs =====" -ForegroundColor Green
Write-Host "  Frontend:  http://localhost:5174"
Write-Host "  Backend:   http://localhost:8000"
Write-Host "  Agent:     http://localhost:40002"
