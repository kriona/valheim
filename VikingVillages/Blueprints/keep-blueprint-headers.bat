@powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0keep-blueprint-headers.ps1"
@echo %cmdcmdline% | "%SystemRoot%\System32\find.exe" /i "/c" >nul && pause
