@echo off
setlocal
set "link=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Genoryn World\Genoryn World.lnk"
if exist "%link%" (
    start "" "%link%"
    exit /b 0
)
set "player=%LOCALAPPDATA%\Programs\Genoryn World\0.4.12\Genoryn World.exe"
if not exist "%player%" set "player=%LOCALAPPDATA%\Programs\Genoryn World\0.4.11\Genoryn World.exe"
if not exist "%player%" set "player=%LOCALAPPDATA%\Programs\Genoryn World\0.4.9\Genoryn World.exe"
if not exist "%player%" set "player=%LOCALAPPDATA%\Programs\Genoryn World\0.4.8\Genoryn World.exe"
if not exist "%player%" set "player=%LOCALAPPDATA%\Programs\Genoryn World\0.4.7\Genoryn World.exe"
if not exist "%player%" set "player=%LOCALAPPDATA%\Programs\Genoryn World\0.4.4\Genoryn World.exe"
if exist "%player%" (
    start "" "%player%"
    exit /b 0
)
echo Install the Genoryn World online player first. Use Local Guest for offline development.
pause
exit /b 1
