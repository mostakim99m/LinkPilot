@echo off
rem Registers LinkPilot (from this folder) and opens Windows Settings to make it the default browser.
cd /d "%~dp0"
LinkPilot.exe --register
