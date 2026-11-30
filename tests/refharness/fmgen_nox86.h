// fmgen (pmdmini) for x64 MSVC: include CRT first, then hide _MSC_VER so fmgen.cpp does not pick its 32-bit inline asm (FM_USE_X86_CODE).
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <math.h>
#include <assert.h>
#include <ctype.h>
#include <limits.h>
#undef _MSC_VER
