@echo off
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
cd /d %~dp0
set SRC=D:\GitLocal\FMOPLTool\_incoming\modizer-master\libs\libfmpmini\libfmpmini
cl /nologo /O2 /std:c11 /experimental:c11atomics /I%SRC% fmp_harness.c %SRC%\fmdriver\fmdriver_fmp.c %SRC%\fmdriver\fmdriver_common.c /Fe:fmpref.exe
