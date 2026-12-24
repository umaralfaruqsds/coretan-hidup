@echo off
rem Menutup Coretan Hidup yang sedang menyala, lalu menyalakan versi terbarunya.
start "" "%~dp0CoretanHidup.exe"
ping -n 3 127.0.0.1 >nul
start "" "%~dp0CoretanHidup.exe" --ganti
