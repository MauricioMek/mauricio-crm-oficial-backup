@echo off
chcp 65001 >nul
title M2K NEXUS — Configurar Senha Administrativa Exclusiva
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Set-M2KAdminPassword.ps1"
pause

