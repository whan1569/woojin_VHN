# VHN TCP Connection Prototype V0.1

2026-12-30 / 신규 독립 프로그램 초안

## 목적

기존 CMS와 분리된 B&R PLC TCP 연결 엔진을 검증한다. TCP Echo만 제공하며 Modbus, 변수 파싱, 센서·출력 매핑, 제어 명령은 구현하지 않는다. 기존 PLC 코드의 재사용이 아니라 AsTCP 함수 호출 형태만 참고한 독립 구현이다.

## 폴더

```text
PLC/VHN_TCP/VhnTcpServer/
  VhnTcpServer.c   - Init/Cyclic, TCP 상태 머신
  VhnTcpServer.typ - 상태 enum
  VhnTcpServer.var - 로컬 FB 및 통신 변수
  Config.h     - 시험 포트, 연결 및 복구 설정
PC/EchoClient.cs - Windows 연결/Echo 테스트
tests/          - POSIX mock 테스트 (AS에 추가하지 않음)
```

## 설치 및 실행: Automation Studio

**기존 TCP1 패키지, CMS 서버 및 기존 프로그램은 수정하지 않는다.** 반드시 구동기와 분리된 시험 PLC/승인된 시험 환경에서 진행하며 실제 제조 설비에 임의로 다운로드하지 않는다.

1. AS Logical View에서 최상위 **VHN_TCP** 패키지를 새로 생성한다.
2. 패키지 안에 ANSI C 프로그램 **VhnTcpServer**를 추가한다. 기존 Server와 이름이 겹치지 않도록 신규 이름을 사용한다.
3. 자동 생성한 .c/.typ/.var 내용 대신 제공된 내용을 넣고 Config.h를 해당 프로그램에 추가한다. AS가 생성하는 Typ.h/Var.h 파일은 수동 생성하지 않는다. AsTCP 라이브러리가 이미 있는지 확인하고 없을 경우 대상 AR과 호환되는 버전을 추가한다.
4. Physical View/Configuration에서 신규 프로그램만 승인된 저우선순위 순환 Task에 배치한다. 시험 주기와 부하는 담당자와 확인한다. 예: 10 ms이면 재시도 100 scan은 약 1초, close 한계 500 scan은 약 5초이다(시간이 아니라 실제 scan 횟수).
5. 빌드한다. 대상 AS/AR 버전에 따라 C 생성 헤더 명칭과 FB 필드, 상태 enum, pIfAddr 바인딩/Close how/enable reset 조건을 확인한다. 이 리포지토리에서는 실제 AS 빌드를 실행하지 못했다.
6. 시험 PLC에 승인된 방식으로 적용 후 Watch에서 `RunRequest=FALSE`인지 확인한다.
7. `BindAddress`에 **시험 PLC의 실제 Ethernet IPv4**를 입력한다. 초기값은 빈 문자열이며, 명시적으로 입력하고 활성화하기 전에는 포트를 열지 않는다.
8. `RunRequest=TRUE`로 설정하고 `State=VHN_ACCEPT (20)`, `ListenerValid=TRUE`, OpenFb.status 및 LastStatus를 확인한다.
9. PC에서 아래 연결 테스트를 실행한다.

포트는 기본 15020(후보, 충돌 여부 확인)이며 기존 CMS 포트와 분리한다. 설정 변경은 현재 접속이 없는 OFF 상태에서 한다. 비인증 Echo 서버이므로 방화벽 및 격리망의 승인된 테스트 PC로 접속을 제한한다.

## PC 연결 테스트 (Windows PowerShell / VS Code)

저장소에서 내려받은 로컬 폴더를 연 후:

```powershell
cd "$env:USERPROFILE\Desktop\woojin_VHN-main\04_프로토타입\03_TCP연결엔진"
New-Item -ItemType Directory -Path bin -Force | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /target:exe /platform:x86 /out:bin\VhnEchoClient.exe PC\EchoClient.cs
```

실제 시험 PLC의 IP를 입력한다. 처음에는 연결만 검사하며 데이터 송신하지 않는다.

```powershell
$ip = Read-Host "Approved test PLC IPv4"
.\bin\VhnEchoClient.exe $ip 15020
```

포트가 신규 Echo 서버의 것임을 확인 후 같은 IP로:

```powershell
.\bin\VhnEchoClient.exe $ip 15020 --echo
```

예상 출력: `[TCP] CONNECTED`, `[ECHO 1] PASS`, `[ECHO 2] PASS`, `[ECHO 3] PASS`. 동일 연결에서 3회 왕복하며 응답 바이트를 검증한다. 종료 후 서버 close/retry 시간이 지난 뒤 재실행해 재접속을 확인한다. 스크립트 실행 정책 변경은 필요하지 않다.

## Watch 변수

| 변수 | 의미 |
|---|---|
| RunRequest | 시험 서버 활성화 요청 (초기 FALSE) |
| BindAddress | 사전 입력할 시험 PLC 바인딩 IP |
| State | OFF/OPEN/ACCEPT/RECEIVE/SEND/CLOSE/RETRY/FAULT |
| ListenerValid / ClientValid | 관리 중인 소켓 유효 플래그 |
| ListenerId / ClientId | 각각의 소켓 ID |
| ConnectionCount | 수락한 접속 수 |
| ReceivedBytes / SentBytes | 성공한 송수신 바이트 누계 |
| LastStatus / LastErrorState | 마지막 FB 오류와 발생 상태 |

시험 종료: **RunRequest=FALSE**, State=OFF(0), 두 Valid=FALSE 확인 뒤 프로그램을 해제한다. Close 오류/지연 한계 시 FAULT(100)로 유지, 소켓 식별값은 보존한다. 자동 재개하지 않으며 시험 환경에서 담당자가 정리 상태를 확인한다. 신규 프로그램 삭제/전송 전에 정상 종료한다.

## 설계 제한

- 단일 클라이언트, 고정 512바이트 수신 버퍼. TCP의 메시지 경계를 가정하지 않고 받은 바이트를 그대로 반송한다.
- 한 스캔마다 상태에 해당하는 FB만 실행하고, 완료 후 enable=0 호출로 리셋한다. 실제 라이브러리의 FB 리셋이 소켓에 미치는 영향은 대상 버전에서 확인한다.
- 송신 BUSY 중 버퍼와 길이는 고정된다. 송신 길이 오류 등은 재송신하지 않고 연결을 종료한다. 부분 송신 이어받기는 프로토타입 범위 외이며 실제 AsTCP의 동작을 확인해야 한다.
- 연결 종료 시 클라이언트와 리스너를 모두 닫고 재개한다. 재접속은 scan 기반 지연 후 가능하다.
- CLOSE의 how=0은 기존 코드에서 관찰된 호출 형태이며 대상 AsTCP 문서에서 확인한다. BUSY 중 비활성화에 따른 FB 취소 처리, Close 오류/timeout 뒤 수동 복구 및 프로그램 EXIT 시 정리 동작도 실제 버전 검증 항목이다.
- 본 프로토타입은 실기 제어용이 아니다. 장시간 부하, 네트워크 장애, PLC 재기동, 실제 라이브러리 및 PC 클라이언트 빌드 검증 전에는 운영 사용 금지.

## 검증 기록

Linux에서 원본 VhnTcpServer.c를 POSIX mock 헤더와 연결해 GCC 엄격 경고 옵션으로 컴파일한 후 실제 로컬 TCP 소켓으로 Echo 시험을 수행한다.

```bash
python3 tests/test_echo.py
```

포함된 mock은 B&R SDK/AR 구현이 아니다. PC의 C# 클라이언트는 이 환경에 C# 컴파일러가 없어 빌드하지 못했다.

검증 결과(호스트): 기본 비활성 확인, 빈 바인딩 주소 거부, 반복 Echo, 512바이트보다 큰 바이너리 스트림, 접속 종료/재접속, 서버 정상 종료. 실 PLC 및 LAN 시험은 아직 미수행.

## 다음 단계

AS 빌드 및 격리된 테스트 PLC에서 연결/Echo를 실측하고, 실제 VHN 변수 계약이 확보된 다음 프로토콜과 레지스터 매핑을 별도로 구현한다.
