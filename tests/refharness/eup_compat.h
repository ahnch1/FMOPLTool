// eupmini는 BSD 형 u_char · u_int를 쓴다 (mingw · zig에는 없음) — 컴파일 때 -include로 넣는다.
#pragma once
#include <sys/types.h>
typedef unsigned char u_char;
typedef unsigned int u_int;
