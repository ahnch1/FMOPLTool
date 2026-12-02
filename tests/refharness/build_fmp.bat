@echo off
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
cd /d %~dp0
set SRC=..\..\_incoming\modizer-master\libs\libfmpmini\libfmpmini
set MZ=..\..\_incoming\modizer-master\src
set CL=/nologo /O2 /std:c11 /experimental:c11atomics /I%SRC% /I%MZ%
set PPZ=ppz8_stub.c %SRC%\fmdriver\ppz8.c %SRC%\fmdriver\fmdriver_common.c
cl fmp_harness.c %SRC%\fmdriver\fmdriver_fmp.c %PPZ% /Fe:fmpref.exe
