# PLC 데이터 취득 실측 증거 — PowerShell/CMD 콘솔 기록

- 문서: VHN-VER-EVIDENCE-001 / Rev.0
- 시험일: 2026-12-29 ~ 2026-12-30
- 대상: 기존 B&R 시험 대상 장비(신규 VHN 장비 아님)
- 출처: 사용자 제공 실제 CMD/PowerShell 출력, 첨부 콘솔 로그, 로컬 소스 조사 및 SDM 응답
- 관련: [01_PLC_TCP직접통신_기술검증.md](01_PLC_TCP직접통신_기술검증.md)

## 1. 이 기록의 목적과 증거 수준

통신 경로를 탐색한 과정부터 실제 PLC 데이터 조회에 성공한 결과까지, 판단에 사용한 입력 명령 및 응답을 보존한다. 단순히 TCP 포트 연결 여부만 확인한 시험과 실제 애플리케이션 데이터 조회에 성공한 시험을 구분한다.

이 문서는 사용자가 전달한 콘솔 출력의 발췌·공개용 비식별화 기록이다. 이번 문서 작성 중 새로운 PLC 접속·재시험은 수행하지 않았다. 모든 터미널 세션을 통째로 복제한 원본은 아니다.

- `[PLC_IP]`, `[PC_IP]`, `[LOCAL_PROJECT]`, `[PORT_B]`, `[PORT_C]`, `XX` 등은 비식별 처리 위치이다. 실제 레지스터 시작 주소와 심볼명도 가렸다.
- 세션 프롬프트, 공백, 반복 출력은 일부 생략하였다. 상태코드, 명령의 종류, 응답 길이, 공개 가능한 측정값, 시각 및 성공·실패 결과는 관찰값을 유지하였다.
- 실제 사내 IP, 사용자명·비밀번호·인증 데이터, 장비 고유번호, 전체 심볼 및 주소 매핑, 원본 PLC 소스는 공개하지 않는다.
- 원본에서 명령 또는 응답의 일부만 확보된 항목은 그 한계를 명시한다. 확인되지 않은 출력을 생성하지 않는다.

### 증거 인덱스

| ID | 시험/조사 항목 | 결과 | 입증 범위 |
| --- | --- | --- | --- |
| E01 | ICMP 및 TCP 연결 | 성공 및 일시 실패 | 네트워크 접근성 |
| E02 | FTP | 서버 응답, 인증 실패 | 서비스 존재, 파일 취득 미검증 |
| E03 | PVI 프로토타입 | 컴파일 오류 후 실행, SERVICE 타임아웃 | SDK를 이용한 읽기 미성공 |
| E04 | ANSL TCP 직접 접속 | 연결 성공, 수신 0 B | TCP만 확인, ANSL 읽기는 미검증 |
| E05 | 캡처 시도 | 카운터 증가, 파일 0패킷 | 패킷 분석 자료 미확보 |
| E06 | SDM HTTP 조회 | HTTP 200, XML 진단 데이터 | HTTP 데이터 경로 확인 |
| E07 | 로컬 프로젝트 조사 | 서버 및 모드 옵션, 레지스터 맵 발견 | 기존 서버 후보와 접근 조건 확인 |
| E08 | CMS 모드 활성화 전후 | 3개 포트 모두 False → True | 테스트 서버 연결 가능 |
| E09 | FC03 단일 읽기 | 12 B 요청, 13 B 정상 응답 | Modbus 읽기 성공 |
| E10 | FC03 일괄 읽기 | 62레지스터, 124 B 데이터 | 다중 레지스터 읽기 성공 |
| E11 | PLC 시각 반복 조회 | 변화하는 시각 5회 취득 | 현재 데이터 반복 조회 성공 |
| E12 | 임의 변수 접근 범위 조사 | 소스 선언 확인, 매핑 미확인 | 변수 존재와 외부 접근 가능성의 차이 |

## 2. E01 — 네트워크 연결 검증

2026-12-29 CMD 발췌:

```text
> ping [PLC_IP]
[PLC_IP]의 응답: 바이트=32 시간<1ms TTL=64
[PLC_IP]의 응답: 바이트=32 시간<1ms TTL=64
[PLC_IP]의 응답: 바이트=32 시간<1ms TTL=64
[PLC_IP]의 응답: 바이트=32 시간<1ms TTL=64
```

```powershell
Test-NetConnection [PLC_IP] -Port 4840
Test-NetConnection [PLC_IP] -Port 11169
```

실제 출력 발췌:

```text
RemotePort       : 4840
PingSucceeded    : True
TcpTestSucceeded : False

RemotePort       : 11169
TcpTestSucceeded : True
```

2026-12-30 재시험에서는 한 차례 11169 접속 실패가 관찰되었으며 이후 같은 대상에 접속 성공하였다. 그 원인은 별도로 확정하지 않았다.

```text
Port   Connected
----   ---------
80     True
21     True
11169  True
4840   False
```

판정: ICMP와 지정 TCP 포트 연결을 확인하였다. 포트가 열려 있다는 것만으로 PLC 변수 읽기 권한이나 프로토콜 호환성이 증명되지는 않는다. 4840 실패는 해당 시험 시점·포트의 접속 결과이다.

## 3. E02 — FTP 접속

```text
> ftp [PLC_IP]
[PLC_IP]에 연결되었습니다.
220 Wind River FTP server 6.8 ready.
500 Invalid command: "OPTS"
331 Password required for user [REDACTED]
530 Authorization failed
로그인하지 못했습니다.
```

판정: FTP 서비스 응답은 확인하였으나 인증이 실패하였다. FTP를 통한 파일 접근 및 CF 카드 취득은 성공하지 않았다. 인증 관련 정보는 공개하지 않는다.

## 4. E03 — PVI SDK 기반 프로토타입 시험

2026-12-29 Windows PowerShell에서 .NET Framework C# 컴파일러로 로컬 테스트 프로그램을 실행하였다.

```powershell
Test-Path "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
& "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /target:exe /platform:x86 /out:bin\VhnReader.exe Program.cs
.\bin\VhnReader.exe --self-test
```

```text
True
[SELF-TEST] PASS: parser and local settings only. No PLC or SDK test.
```

PVI DLL을 참조한 최초 빌드 시:

```text
PviProbe.cs(111,20): error CS0104: 'Exception'은(는) 'System.Exception' 및 'BR.AN.PviServices.Exception' 사이에 모호한 참조입니다.
PviProbe.cs(123,16): error CS0104
PviProbe.cs(131,16): error CS0104
```

후속 실행 결과:

```text
> .\bin\VhnReader.exe --ip [PLC_IP] --diagnose
[TCP] Reachable; PVI session/variable NOT tested.

> .\bin\VhnReader.exe --ip [PLC_IP] --port 11169 --timeout-ms 5000
[PVI] TimeoutException: SERVICE response timed out.
[CLEANUP] SERVICE disconnect requested.
```

PVI Manager 프로세스 존재도 `Get-Process *pvi*`로 확인하였다.

판정: 로컬 파서 시험은 통과하였고 네트워크 연결은 가능하였으나 PVI SERVICE 응답 타임아웃으로 세션·변수 읽기는 확인하지 못하였다. 타임아웃의 근본 원인 및 라이선스 문제 여부는 미확정이다.

## 5. E04 — ANSL 직접 통신 프로토타입

```powershell
& "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /target:exe /platform:x86 /out:bin\AnslDirect.exe Program.cs
$LASTEXITCODE
.\bin\AnslDirect.exe --self-test
```

```text
0
[SELF-TEST] PASS: argument validation, loopback binary receive and no-send check. No PLC/ANSL test.
```

```text
> .\bin\AnslDirect.exe --probe --ip [PLC_IP] --port 11169 --timeout-ms 5000 --listen-ms 3000 --hex
[MODE] TCP-only, zero application bytes sent; no ANSL session, no variable read.
[TARGET] [PLC_IP]:11169
[TCP] Connected in 2 ms; local=[PC_IP]:[EPHEMERAL_PORT]
[RX] 0 byte(s); idle-window-expired
[ANSL] NOT TESTED. [VARIABLE READ] NOT TESTED.
```

SDK 파일 인벤토리 출력 일부:

```text
[SUMMARY] dirs=20000, matches=25, UIF candidates=0, AS managed=3, skipped/errors=0
[LIMIT] Search capped. Use --root with the precise SDK folder if needed.
[UIF] No explicitly named UIF candidate found; absence not proven.
```

판정: 애플리케이션 데이터를 전송하지 않은 TCP 접속만 입증하였다. 2 ms는 연결 측정값이며 ANSL 변수 읽기 지연이 아니다. 조회 요청 형식·세션·응답 디코딩은 미검증이다.

## 6. E05 — 패킷 수집 시도

2026-12-30 최초 일반 권한 실행:

```text
> pktmon status
PktMon 드라이버와 통신하지 못했습니다.: 액세스가 거부되었습니다.
```

관리자 권한 환경에서 대상 IP/포트를 제한한 수집 시험(명령 발췌):

```powershell
pktmon status
pktmon filter list
pktmon filter add VhnReadOnly -t TCP -i [PLC_IP] -p 11169
pktmon start --capture --pkt-size 0 --file-name $etl --file-size 16
Test-NetConnection [PLC_IP] -Port 11169
pktmon counters
pktmon stop
pktmon etl2pcap $etl --out $pcap
pktmon filter remove
```

실제 관찰 결과(일부):

```text
TcpTestSucceeded : True

NIC counters:
Lower Rx 4 packets 242 bytes
Lower Tx 4 packets 228 bytes

총 패킷:       0
패킷 삭제 수:   0
형식화된 패킷:   0
```

```text
Name             Length
----             ------
vhn_test2.etl     17053
vhn_test2.pcapng    168
```

```text
[TRACE] Offline TCP evidence only; no ANSL decoding and no PLC query.
[SUMMARY] packets=0; matched=0; flows=0; truncated=0; unsupported=0; exact duplicates=0
[TX] segments=0; segment bytes=0
[RX] segments=0; segment bytes=0
[NO PAYLOAD] Check filter, capture timing and interface.
```

판정: NIC 카운터와 TCP 접속은 확인했으나 저장된 수집 파일에서 애플리케이션 패킷을 얻지 못하였다. 이 기록은 ANSL 패킷 구조 분석 또는 변숫값 조회의 성공 증거로 사용하지 않는다.

## 7. E06 — HTTP/SDM 데이터 확인

```powershell
$r = Invoke-WebRequest -Uri "http://[PLC_IP]/sdm/index.html" -UseBasicParsing -TimeoutSec 5
$r.StatusCode
$r.Content
```

```text
200
<title>B&amp;R System Diagnostics Manager</title>
```

SDM 페이지 자료를 직접 조회한 결과:

```powershell
$r = Invoke-WebRequest -Uri "http://[PLC_IP]/sdm/svg.cgi?type=getpage&page=page_1.svg&size=1" -UseBasicParsing -TimeoutSec 5
$r.StatusCode
$r.Content.Length
```

```text
200
76659
```

브라우저의 SDM 조회 요청 및 응답을 확인하였다. 사용자가 제공한 XML 응답에서 진단 데이터 일부를 발췌하면 다음과 같다. 태그 주변의 다른 필드는 생략하였다.

```xml
<sdmWgMessage>
  <Edit>
    <SDM_CPU_temp_C><Text>372</Text></SDM_CPU_temp_C>
    <SDM_Cur_Usage><Text>30</Text></SDM_Cur_Usage>
    <SDM_Op_Hours><Text>1632</Text></SDM_Op_Hours>
    <SDM_Power_On_Cyc><Text>137</Text></SDM_Power_On_Cyc>
    <SDM_targetTimeYear><Text>2026</Text></SDM_targetTimeYear>
    <SDM_targetTimeMonth><Text>12</Text></SDM_targetTimeMonth>
    <SDM_targetTimeDay><Text>30</Text></SDM_targetTimeDay>
    <SDM_targetTimeHour><Text>13</Text></SDM_targetTimeHour>
    <SDM_targetTimeMinute><Text>17</Text></SDM_targetTimeMinute>
  </Edit>
  <Edit><SDM_targetTimeSecond><Text>56</Text></SDM_targetTimeSecond></Edit>
</sdmWgMessage>
```

별도 응답의 동일 진단 필드에서는 CPU 온도 원시값 370과 13:22:00의 시각 필드가 확인되었다. 위 온도 원시값은 실제 단위·스케일을 검증하지 않았으므로 섭씨 온도로 단정하지 않는다.

판정: HTTP 서비스를 이용한 설비 시스템 정보·진단 데이터 취득은 성공하였다. 일반 PLC 애플리케이션 변수, I/O 전체 값 및 임의 변수 변경이 이 경로에서 가능한지는 확인하지 않았다.

## 8. E07 — 기존 PLC 프로젝트 소스 조사

사용자가 로컬 Automation Studio 프로젝트의 파일을 조회하였다. 아래 명령은 실제 조사한 명령에서 로컬 경로 및 심볼을 비식별 처리한 발췌이다.

```powershell
Get-ChildItem $root -Recurse -File |
    Where-Object { $_.FullName -match "Server|opcmap" } |
    Select-Object FullName
Get-Content "$root\[SERVER_PATH]\Server.c"
Get-Content "$root\[SERVER_PATH]\Server.var"
Get-Content "$root\[SERVER_PATH]\Server.typ"
Get-Content "$root\[SERVER_PATH]\mb_map.c" -TotalCount 150
Get-ChildItem $root -Recurse -File -Include *.h,*.typ |
    Select-String -Pattern "MODBUS_TCP_MODE|WOOJIN_TCP_MODE|E_MB_RD_HOLDING_REG|CMS_FUNCCODE_READ"
```

확인한 구조(원본 코드 인용이 아닌 조사 결과 요약):

- TCP 서버 프로그램 및 해당 변수/타입 선언 파일.
- 기존 통신 모드: 비활성, Modbus TCP 및 자체 프로토콜.
- 통신 모드 값에 따라 서버가 초기화되고 요청 처리 경로가 선택되는 구조.
- Modbus 읽기 기능 코드 03 및 애플리케이션 내부 변수와 레지스터를 연계하는 매핑 파일.
- HMI 설정 화면에 통신 모드와 연계된 변수 바인딩 존재.

판정: 기존 프로젝트에 외부 데이터 요청을 처리하는 애플리케이션 통신 경로가 존재한다는 근거를 확보하였다. 소스 조사만으로 실제 운전 중 서버의 활성 상태나 설치 바이너리의 동일성을 확정하지 않는다. 다음 시험에서 포트 개방 및 정상 응답을 별도로 확인하였다.

## 9. E08 — CMS 통신 모드 활성화 전후 비교

사용자가 테스트 대상으로 사용한 기존 장비에서 HMI의 CMS 통신 모드를 활성화한 전후 PowerShell 결과이다. 표준 Modbus TCP 포트 502 외의 사내 추가 포트는 대체 표기하였다.

명령 형식:

```powershell
foreach ($port in @([TEST_PORTS])) {
    Test-NetConnection [PLC_IP] -Port $port |
        Select-Object RemoteAddress, RemotePort, TcpTestSucceeded
}
```

실제 활성화 전:

```text
RemoteAddress  RemotePort  TcpTestSucceeded
-------------  ----------  ----------------
[PLC_IP]       502         False
[PLC_IP]       [PORT_B]    False
[PLC_IP]       [PORT_C]    False
```

실제 활성화 후:

```text
RemoteAddress  RemotePort  TcpTestSucceeded
-------------  ----------  ----------------
[PLC_IP]       502         True
[PLC_IP]       [PORT_B]    True
[PLC_IP]       [PORT_C]    True
```

판정: 통신 모드 변경 전후로 세 포트 모두 접속 상태가 달라졌다. 실제 애플리케이션에서 Modbus 프로토콜을 처리하는지는 E09에서 확인한다. 포트 개방이 VHN 필수 사양 또는 안전한 쓰기 권한 확보를 의미하지는 않는다.

## 10. E09 — Modbus TCP 단일 데이터 읽기

PowerShell에서 .NET TcpClient를 사용한 실제 요청 코드의 핵심 부분(비식별 발췌):

```powershell
$client = New-Object System.Net.Sockets.TcpClient
# PC에서 직접 연결. 실제 IP와 읽기용 등록 주소는 비공개.
$client.ReceiveTimeout = 3000
$client.SendTimeout = 3000
# ConnectAsync 후 GetStream(), FC03 요청 송신
# [실제 요청] Transaction=1, Protocol=0, Length=6,
# Unit=1, Function=3, 조사된 시작주소, Quantity=2
$stream.Write($request, 0, $request.Length)
$header = Read-Exact $stream 6
$length = ([int]$header[4] * 256) + $header[5]
$body = Read-Exact $stream $length
```

실제 콘솔 출력:

```text
[TX] 00-01-00-00-00-06-01-03-XX-XX-00-02
[RX] 00-01-00-00-00-07-01-03-04-00-00-00-00
[VARIABLE] [REDACTED: 누적 사이클 관련 변수]
[LOW WORD] 0
[HIGH WORD] 0
[VALUE] 0
```

TX에서 실제 시작주소 2바이트만 비식별 처리하였다. 응답 프레임은 실제 관찰한 값 그대로이다.

| 확인 항목 | 결과 |
| --- | --- |
| 요청 길이 | 12 B |
| 응답 길이 | 13 B |
| Transaction ID | 1 |
| Protocol ID | 0 |
| MBAP Length | 7 (응답) |
| Unit ID | 1 |
| Function | 03 |
| 데이터 길이 | 4 B / 2 register |
| 해석된 값 | 0 |

판정: PC 표준 TCP 소켓에서 기존 PLC 애플리케이션 통신 서버로 정상 FC03 읽기 응답을 얻었다. 0은 당시 반환된 값이며 정확한 변수 매핑과 값 해석을 단독으로 보증하지 않는다.

## 11. E10 — 62레지스터 일괄 조회

출처: 사용자 첨부 원본 콘솔 로그. 요청과 결과 일부를 비식별화하였다.

```text
[TX] 00-01-00-00-00-06-01-03-XX-XX-00-3E

Address   Variable   Value
-------   --------   -----
[MASKED]  [MASKED]       0
[MASKED]  [MASKED]       0
[MASKED]  [MASKED]       0
[MASKED]  [MASKED]       0
[MASKED]  [MASKED]       0
[MASKED]  [MASKED]       0
[MASKED]  [MASKED]       1
[MASKED]  [MASKED]       2

[Machine Alias]
[Recipe Name]
[STATUS] READ SUCCESS
```

원본에서 문자열 2종은 빈 출력이었다. 주소/심볼을 가렸으며 위 8개의 출력 값과 순서는 유지하였다.

원본의 `[RAW DATA]` 줄을 바이트로 파싱하여 확인한 결과(원본의 데이터 전체와 전체 매핑은 공개하지 않음):

| 항목 | 결과 |
| --- | ---: |
| 요청 레지스터 수 (0x003E) | 62 |
| 실제 원본 RAW DATA 바이트 수 | 124 |
| 0이 아닌 바이트 수 | 4 |
| 원본에서 읽은 개별 값 | 0, 0, 0, 0, 0, 0, 1, 2 |

당시 실행한 코드의 판정 조건은 정상 Function 03, Byte Count 124, MBAP Length 127 및 Transaction/Protocol/Unit ID 일치였다. 모든 검사를 통과한 뒤 READ SUCCESS가 출력되었다.

판정: 단일 레지스터 요청을 넘어 연속 62레지스터를 한 요청으로 조회하고 124바이트 응답 데이터를 획득하였다. 비영(非零) 값도 확인하였다. 모든 개별 변수의 의미·스케일을 대조 검증했다는 의미는 아니다.

## 12. E11 — PLC 시각 변수 반복 조회(현재값 취득)

실제 사용자 제공 PowerShell 출력. 시각은 보이는 그대로 유지하였다.

```text
Year   : 2026
Month  : 12
Day    : 30
Hour   : 14
Minute : 3
Second : 32

Year   : 2026
Month  : 12
Day    : 30
Hour   : 14
Minute : 3
Second : 34

Year   : 2026
Month  : 12
Day    : 30
Hour   : 14
Minute : 3
Second : 37

Year   : 2026
Month  : 12
Day    : 30
Hour   : 14
Minute : 3
Second : 40

Year   : 2026
Month  : 12
Day    : 30
Hour   : 14
Minute : 3
Second : 42
```

| 회차 | PLC 반환 날짜·시각 | 직전 샘플과 시각 차이 |
| ---: | --- | ---: |
| 1 | 2026-12-30 14:03:32 | — |
| 2 | 2026-12-30 14:03:34 | 2초 |
| 3 | 2026-12-30 14:03:37 | 3초 |
| 4 | 2026-12-30 14:03:40 | 3초 |
| 5 | 2026-12-30 14:03:42 | 2초 |

최초와 최종 샘플의 PLC 시간 차이: 10초. 표시된 샘플 사이의 평균 PLC 시간 차이: 2.5초. 이는 통신 왕복 지연, 최대 취득 주파수 또는 PC측 고해상도 샘플 타임이 아니다.

판정: 이전 FC03 조회에서 값 0만 반환되는 경우와 달리 자연적으로 변화하는 PLC 시간 데이터를 반복 취득한 결과이다. 단순 포트 연결이나 고정 응답이 아니라 변화하는 데이터의 취득 가능성을 보여준다. 해당 회차의 완전한 실행 명령과 원시 TX/RX 프레임은 이 공개 증거 기록에 확보되어 있지 않으므로 추가 재구성하지 않았다. 현재값의 정확성에 대한 독립적 시계 대조 및 실시간 제어 성능은 미검증이다.

## 13. E12 — 실제 변수 존재와 외부 접근 범위 구분

추가로 기존 HMI 화면보호 시간 설정 관련 변수의 선언과 화면 바인딩을 로컬 프로젝트에서 조사하였다.

```powershell
Get-ChildItem $root -Recurse -File |
    Select-String -Pattern "[REDACTED_SYMBOL]" |
    Select-Object Path, LineNumber, Line |
    Format-List
```

관찰: 전역 RETAIN UINT 선언 및 초기화 코드, Visualization 데이터 소스와 페이지 바인딩을 발견하였다. 해당 심볼의 기존 CMS 레지스터 매핑은 확인하지 못하였다. 실제 쓰기 요청은 수행하지 않았다.

판정: PLC에서 변수가 존재한다는 사실과 특정 통신 서버에서 그 변수의 데이터에 접근할 수 있다는 사실은 별개다. VHN의 실제 변수 인벤토리 및 외부 접근 맵이 별도 필요하다.

## 14. 원본 근거 추적

원본 파일은 회사 내부 정보 및 프로그램 소스가 포함되어 있으므로 공개 저장소에는 업로드하지 않는다. 사내 승인된 환경에서 동일 원본을 대조할 수 있도록 두 첨부 텍스트의 파일 바이트 SHA-256을 기록한다. 해시는 원본 대조용이며 시험의 독립 인증이나 진위를 단독으로 보증하지 않는다.

| 원본 첨부 파일 | 내용 | SHA-256 |
| --- | --- | --- |
| 붙여넣은 텍스트(1)(20261230-044528).txt | 서버·매핑 소스 조사 콘솔 | `9109da54eafd9797afb22c251868b2b076e54296d4c25f0a772fdf94367f1d97` |
| 붙여넣은 텍스트(1)(20261230-050511).txt | 62레지스터 조회 명령/출력 및 매핑 조사 | `15b6836dc94af320795324c2ade171a14203008d5e6094a81cb96e967358fc3a` |

기타 자료: 2026-12-29~30 사용자 제공 채팅 내 콘솔 출력 및 HTTP XML 응답. 이들의 원본 세션 전체 또는 PCAP 원본은 공개 증거로 제공하지 않는다.

## 15. 최종 검증 범위

- 성공: 기존 장비의 직접 TCP 연결, 기존 CMS 서버를 통한 FC03 단일·일괄 데이터 조회, 변화하는 날짜·시간 데이터 반복 조회.
- 별도 경로 성공: HTTP SDM 진단 데이터 조회.
- 실패 또는 미검증: FTP 인증/파일 취득, PVI SERVICE 연결, ANSL 직접 세션 및 변수 조회, 패킷 캡처 파일 내 데이터 확보, OPC UA 기본 포트 연결.
- 미검증: VHN 대상 장비 연동, 실제 압력/모터/I/O 데이터 매핑 정확성, 변수 쓰기 및 구동, 실시간 제어, 통신 지연·처리량·재접속·부하 및 장시간 안정성.

이 결과를 기존 장비에서의 직접 데이터 취득 기술 실증 근거로 사용하되 VHN HMI 및 제어 시스템의 완성·인수 증거로 해석하지 않는다.
