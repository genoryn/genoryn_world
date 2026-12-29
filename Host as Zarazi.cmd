@echo off
cd /d "%~dp0"
set "py=C:\ProgramData\anaconda3\python.exe"
if not exist "%py%" set "py=python"
"%py%" session.py --zarazi
if errorlevel 1 pause
