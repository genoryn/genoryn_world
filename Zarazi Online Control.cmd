@echo off
cd /d "%~dp0"
"C:\ProgramData\anaconda3\python.exe" control.py 
if errorlevel 1 pause
