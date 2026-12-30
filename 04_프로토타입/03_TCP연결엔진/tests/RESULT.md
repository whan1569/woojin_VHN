# 호스트 모의 검증 기록

2026-12-30 / Linux GCC, POSIX mock, loopback 실제 TCP.

```text
[BUILD] PASS (host mock; not AS)
[ECHO] PASS repeated and >512-byte binary stream
[RECONNECT] PASS
connections=2 rx=1302 tx=1302 listener=0 client=0 state=0
[STOP] PASS
[LIMIT] POSIX mock only; vendor FB and actual PLC not tested.
```

실제 PLC 프로그램의 AS 빌드, 설치된 AsTCP의 FB 동작, C# 클라이언트 빌드 및 PLC 실장비 테스트는 미수행. 이 결과를 PLC 통신 검증 완료로 해석하지 않는다.
