@echo off
chcp 65001 >nul
title FoodDelivery API PR6
cd /d "%~dp0FoodDelivery\FoodDelivery.Api"
dotnet run --launch-profile http
cmd /k
