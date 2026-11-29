# 기준 프로그램 (원본 C 드라이버로 레지스터 기록 만들기)

modizer 대조 M3 (일본 FM 드라이버를 C#으로 옮기기)에서, 옮긴 코드가 원본과 똑같이 움직이는지 보려고 쓴다.
원본 C (`_incoming/modizer-master/libs/libfmpmini`)를 그대로 컴파일하고, C# 쪽 `OpnaHost`와 같은 타이머 흉내
(55,467Hz 표본, 타이머 B = (256 − 값) × 16, A = 1024 − 값)로 돌려 OPNA 쓰기를 글로 낸다.

- 형식: 레지스터 쓰기마다 `레지스터 값` (16진, 소문자), 타이머 인터럽트마다 `i`. 윈도에서 C가 CRLF로 쓰므로 비교 전에 CR을 뺀다.
- C# 쪽 같은 기록: `AdlibComposer.SelfTest --fmptrace 곡 출력 [초] [pvi]`

## FMP

1. `build_fmp.bat` (Visual Studio 2022 Build Tools, `/std:c11 /experimental:c11atomics` 필요) → `fmpref.exe`
2. `fmpref.exe 곡.OPI 출력.txt 120 [음색.PVI]` — 되풀이 2번 또는 초까지
3. 2026-11-30: hoot zip 10개의 FMP 곡 230개 모두 120초까지 C#과 줄마다 같음. SelfTest에는 10곡 (60초)의 SHA-256만 넣었다 (`ModizerFormatTests.FmpRefs`).

이 폴더는 빌드에 들어가지 않는다 (참고용 소스).
