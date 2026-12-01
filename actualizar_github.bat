@echo off
chcp 65001 >nul
cd /d "%~dp0"
git pull --rebase origin main
git add .
set /p MSG=Describe el cambio: 
git commit -m "%MSG%"
git push
pause
