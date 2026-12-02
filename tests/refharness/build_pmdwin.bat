@echo off
rem PMDWin (pmdmini-master) reference: PMD86 (P86) and PPS calls. Sources untouched; pmdwin.cpp gets pmdwin_log.h forced-included.
rem fmgen is built without WINDOWS (stdio file branch), pmdwin with WINDOWS (packed P86/PPS headers).
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
cd /d %~dp0
set P=..\..\_incoming\pmdmini-master\src
set CF=/nologo /O2 /EHsc /w /source-charset:.1252 /D_int64=pmd_int64 /D__PACKED__= /DHAVE_STRNICMP /D_CRT_SECURE_NO_WARNINGS /D_ALLOW_KEYWORD_MACROS /Dprivate=public /Dprotected=public /I%P%\pmdwin /I%P%\fmgen
if not exist obj_pmdwin mkdir obj_pmdwin
cl %CF% /FI%~dp0fmgen_nox86.h /c /Foobj_pmdwin\ %P%\fmgen\fmgen.cpp %P%\fmgen\fmtimer.cpp %P%\fmgen\opna.cpp %P%\fmgen\psg.cpp %P%\fmgen\file.cpp || exit /b 1
cl %CF% /DWINDOWS /c /Foobj_pmdwin\ %P%\pmdwin\opnaw.cpp %P%\pmdwin\p86drv.cpp %P%\pmdwin\ppsdrv.cpp %P%\pmdwin\ppz8l.cpp %P%\pmdwin\table.cpp %P%\pmdwin\util.cpp || exit /b 1
cl %CF% /DWINDOWS /FIpmdwin_log.h /I. /c /Foobj_pmdwin\ %P%\pmdwin\pmdwin.cpp pmdwin_harness.cpp || exit /b 1
cl /nologo obj_pmdwin\*.obj /Fe:pmdwinref.exe
