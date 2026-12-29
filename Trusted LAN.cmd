@echo off
cd /d "%~dp0"
set "py=C:\ProgramData\anaconda3\python.exe"
if not exist "%py%" set "py=python"
"%py%" lan.py
if errorlevel 1 pause
