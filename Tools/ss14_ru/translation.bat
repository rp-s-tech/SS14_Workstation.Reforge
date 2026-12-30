@echo off
setlocal
python -B -X utf8 "%~dp0translation.py" %*
exit /b %errorlevel%
