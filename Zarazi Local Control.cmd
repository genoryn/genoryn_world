@echo off
cd /d "%~dp0"
"C:\ProgramData\anaconda3\python.exe" control.py --local
if errorlevel 1 pause
