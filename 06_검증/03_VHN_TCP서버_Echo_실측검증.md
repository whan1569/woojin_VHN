# VHN 자체 TCP 서버 실측 검증

- 시험일: 2026-12-30
- 대상: B&R PLC `VhnTcpServer` Program
- 상태: VERIFIED (TCP 연결 및 단일 Echo 시험 한정)
- 근거: 개발자가 제공한 PowerShell 실행 결과

## 1. 배경 및 목적

기존 CMS의 TCP 서버 실행 구조를 참고하여 독립 Program을 구성하고 PLC에 Transfer하였다. PC에서 신규 서버의 TCP 연결 및 양방향 송수신 가능 여부를 확인한다. Task Class 번호와 실행 주기는 별도 확인 대상이다.

## 2. 시험 환경

| 항목 | 값 |
|---|---|
| PLC IP | 172.16.135.47 |
| PC IP | 172.16.135.40 |
| TCP 포트 | 15020 |
| 클라이언트 | Windows PowerShell / .NET TcpClient |
| 수신 타임아웃 | 3000 ms |

## 3. TCP 연결 시험

```powershell
Test-NetConnection -ComputerName 172.16.135.47 -Port 15020
```

실측 콘솔 출력:

```text
ComputerName     : 172.16.135.47
RemoteAddress    : 172.16.135.47
RemotePort       : 15020
InterfaceAlias   : 이더넷
SourceAddress    : 172.16.135.40
TcpTestSucceeded : True
```

판정: PASS.

## 4. Echo 송수신 시험

```powershell
$client = New-Object System.Net.Sockets.TcpClient
try {
    $client.Connect("172.16.135.47", 15020)
    $stream = $client.GetStream()
    $stream.ReadTimeout = 3000
    $message = "VHN_TEST_001"
    $data = [System.Text.Encoding]::ASCII.GetBytes($message)
    $stream.Write($data, 0, $data.Length)
    $buffer = New-Object byte[] 1024
    $received = $stream.Read($buffer, 0, $buffer.Length)
    $response = [System.Text.Encoding]::ASCII.GetString($buffer, 0, $received)
    Write-Host "TX: $message"
    Write-Host "RX: $response"
    Write-Host "PASS: $($message -ceq $response)"
}
finally {
    $client.Close()
}
```

실측 콘솔 출력:

```text
TX: VHN_TEST_001
RX: VHN_TEST_001
PASS: True
```

판정: PASS. ASCII 12바이트 시험 문자열의 송수신 일치 확인.

## 5. 검증 결과 및 한계

| 검증 항목 | 상태 |
|---|---|
| TCP 포트 15020 연결 | VERIFIED |
| PC → PLC 송신 및 응답 반환 | VERIFIED |
| 단일 Echo 문자열 일치 | VERIFIED |
| 실제 PLC 변수 읽기 및 데이터 매핑 | TBD |
| 반복 요청, 재접속, 통신 단절 처리 | TBD |
| TCP 분할/병합 수신 및 메시지 프레이밍 | TBD |
| Task 실행 주기, CPU 부하, 장시간 안정성 | TBD |
| 실제 VHN 장비 통합 검증 | TBD |

본 결과는 자체 TCP 서버 경로의 통신 가능성을 입증하며, 생산용 통신 인터페이스의 완성이나 안전성 검증을 의미하지 않는다. 소스 버전, Task 설정 및 패킷 캡처는 본 기록에서 독립적으로 확인하지 않았다.

## 6. 후속 작업

1. 읽기 전용 실제 PLC 변수 매핑 및 응답 구현.
2. 데이터 식별자, 자료형, 바이트 순서 및 메시지 프레이밍 정의.
3. 반복 송수신, 연결 종료 및 재접속, 오류 처리 검증.
4. Task 부하와 제어 사이클 영향 확인 후 PC 데이터 취득 엔진 연동.

기존 CMS 및 타 프로토콜 조사 기록은 보존하며, 자체 TCP 서버는 후속 구현 후보로 실측 근거를 확보한 상태로 관리한다.
