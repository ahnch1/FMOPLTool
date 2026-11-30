@echo off
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
cd /d %~dp0
set SRC=..\..\_incoming\modizer-master\libs\libfmpmini\libfmpmini
cl /nologo /O2 /std:c11 /experimental:c11atomics /I%SRC% pmd_harness.c %SRC%\fmdriver\fmdriver_pmd.c %SRC%\fmdriver\fmdriver_common.c /Fe:pmdref.exe
