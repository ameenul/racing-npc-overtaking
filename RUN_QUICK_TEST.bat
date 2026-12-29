@echo off
cd /d "%~dp0"
python -m pip install numpy
python Skrip\check_tables.py
python Skrip\rerun.py quick
pause
