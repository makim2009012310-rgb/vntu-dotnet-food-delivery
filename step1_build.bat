@echo off
chcp 65001 >nul
cd /d "%~dp0FoodDelivery"
if not exist "FoodDelivery.Api\app.db" echo Поклади app.db з кіту у FoodDelivery\FoodDelivery.Api\
dotnet build FoodDelivery.sln
pause
