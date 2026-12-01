@echo off
chcp 65001 >nul
cd /d "%~dp0"
where git >nul 2>nul || (echo Falta Git. Instalalo desde https://git-scm.com/download/win y vuelve a ejecutar. & pause & exit /b)
git config user.name >nul 2>nul || set /p NOMBRE=Tu nombre para los commits: 
if defined NOMBRE git config --global user.name "%NOMBRE%"
git config user.email >nul 2>nul || set /p CORREO=Tu correo de GitHub: 
if defined CORREO git config --global user.email "%CORREO%"
if not exist .git git init
git add .
git commit -m "Proyecto Parque Tecnologico Virtual TECSUP - version FrameVR v27"
git branch -M main
git remote get-url origin >nul 2>nul || git remote add origin https://github.com/extrellaortega97-creator/Innovacion-proyectofinal.git
git push -u origin main
echo.
echo Listo. Si pidio iniciar sesion, usa tu cuenta de GitHub en la ventana del navegador.
pause
