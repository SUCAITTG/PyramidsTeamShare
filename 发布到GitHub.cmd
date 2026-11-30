@echo off
chcp 65001 >nul
title Publish Pyramids Team Share to GitHub
echo.
echo   This will sign you in to GitHub (once) and publish the repository
echo   and the release package. Follow the prompts.
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\publish-github.ps1"
echo.
echo   Finished. Press any key to close.
pause >nul
