# 02 — ANSL 직접 통신 기반 (M1-B)

상태: **v0.1 TCP 기반 — 사용자 Windows 빌드·루프백·테스트 대상 TCP 접속 검증 완료. PLC 변수 취득 미구현.** (2026-12-29)

**다음 단계:** [실제 조회 검증 및 오프라인 통신 관찰 도구](03_조회검증.md). 기존 SDK 탐색을 반복하지 않고 정상 AS 조회의 TCP 송수신 근거를 확인한다. `AnslTrace.cs`는 별도 오프라인 분석기이며 직접 조회 엔진은 아니다.

## 목적과 범위

01_PLC데이터취득은 보존한다. 이 경로는 C# 클라이언트에서 B&R 제어기와 직접 통신하기 위한 별도 연구용 PoC이다. 제조사 ANSL UIF 네이티브 개발 인터페이스를 우선 검증하되, 필요하다면 별도의 원시 TCP 프로토콜 구현을 검토한다. UIF의 Windows 지원, 현행 SDK ABI 및 PVI Manager 비의존성은 실제 SDK/샘플로 검증한다. 현재 코드에는 B&R DLL 참조나 PVI Manager 접속이 전혀 없으며, 그만큼 ANSL 세션을 구성하는 기능도 없다.

- C# 4 문법 / Windows .NET Framework 4.x / x86 초기 대상.
- 사용자 지정 대상 IPv4, TCP 포트, 타임아웃.
- 1회 TCP 연결, 제한된 시간(최대 5초) 동안 최대 4096바이트 수신, 종료. 응용 페이로드 송신 없음. 재접속·반복 연결 없음.
- 로컬 SDK 파일명 검색, DLL 로드나 헤더 복제 없이 후보 경로 구분.
- 루프백 테스트 데이터는 임의 테스트 바이트이며 실제 ANSL 프레임이 아니다.
- 설비 설정 변경, 변수 쓰기, 제어, 인증 처리, 파일 전송, 프로토콜 추정 패킷 전송, 자동 탐색 기능 없음.
- 실제 설비 정보/IP/태그/인증 정보, SDK 원본, 통신 덤프를 공개 저장소에 올리지 않는다.

## 빌드 및 테스트

PowerShell에서 이 디렉터리로 이동 후 아래 명령 실행. 별도 IDE나 NuGet 패키지를 요구하지 않는다. 조직 보안 정책에서 실행이 허용된 방식만 사용한다.

```powershell
New-Item -ItemType Directory -Path bin -Force | Out-Null
& "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /target:exe /platform:x86 /out:bin\AnslDirect.exe Program.cs
if ($LASTEXITCODE -eq 0) { .\bin\AnslDirect.exe --self-test }
```

또는 허용된 환경에서 `build.cmd` 실행. 빌드 실패 시 이전 실행 파일을 검사 결과로 사용하지 않는다.

### 1. SDK 확인 (네트워크 연결하지 않음)

```powershell
.\bin\AnslDirect.exe --sdk-inventory
```

설치/압축 해제 위치를 별도로 지정할 수 있다.

```powershell
.\bin\AnslDirect.exe --sdk-inventory --root "C:\BrAutomation\PVI"
```

기본 검색은 PVI, AS, AS412 폴더 또는 직접 지정한 SDK 루트에서 제한적으로 수행한다. 특히 `An\Ansl` 하위 문서, 헤더, 샘플, 네이티브 라이브러리를 찾는다. `BR.AS.ANSLServices.dll`은 AS 관리형 DLL로 별도 표시하며 UIF로 간주하지 않는다. 이름 기반 탐색이므로 결과 없음은 미설치 확정 근거가 아니다. 경로 및 바이너리 존재 여부만으로 API 호환성이나 통신 성공을 판정하지 않는다.

### 2. TCP 수신 확인 (선택)

이미 TCP 연결 성공을 확인했다면 1번과 SDK 샘플 검증을 우선한다. 대상은 동작부가 분리된 승인된 진단용 테스트 장비로 제한한다. Runtime 버전 및 제조사 통신 호환성 확인 후 실행하고, 생산 운전 중인 설비에는 적용하지 않는다.

```powershell
$targetIp = Read-Host "승인된 테스트 장비 IPv4"
.\bin\AnslDirect.exe --probe --ip $targetIp --port 11169 --timeout-ms 5000 --listen-ms 1000
```

기본 출력은 연결 시간, 로컬 엔드포인트, 수신 바이트 수, 종료 원인이다. `--hex`를 추가하면 받은 바이트를 콘솔에 표시한다(내부 분석용, 외부 공유 금지). 0바이트 수신은 서버가 요청을 기다리는 등 여러 이유가 있을 수 있으며 실패/성공 판정 근거가 아니다. 종료 코드는 0=실행 완료, 1=예외, 2=인수 오류. 0도 ANSL 연결이나 변수 읽기 성공을 뜻하지 않는다.

## 왜 ANSL UIF를 확인하는가?

B&R Community의 기술 답변에 따르면 원시 ANSL 프로토콜 설명은 공개되어 있지 않다. 공개된 ANSL 객체 설명(CPU, Task, PV, /RO 등)은 SDK 차원의 접근 규칙이며 전송 프레임 규격이 아니다. 하지만 공식 SDK 배포본에는 ANSL UIF용 문서·샘플이 존재하며, 4.12 개발 패키지 샘플로 접속 및 변수 읽기/Task 목록 계열 기능을 검증한 사례가 있다. 설치한 SDK의 버전, 라이선스, 대상 AR 호환성 및 Windows에서 사용할 실제 DLL/호출 규약을 확인한 이후에만 C# 네이티브 어댑터를 구현한다. 별도 실행 프로세스에 의존하지 않는지는 아직 검증하지 않았다.

참고 자료 (2026-12-29 확인):

- [B&R Community — ANSL Protocol](https://community.br-automation.com/t/ansl-protocol/7256)
- [B&R Community — Reading variable list using ANSL UIF library](https://community.br-automation.com/t/reading-variable-list-using-ansl-uif-library/8180)
- [B&R Community — Native way to read PLC Configuration Version](https://community.br-automation.com/t/native-way-to-read-plc-configuration-version/5047)
- [B&R 공식 Development Setup (4.12 선택 가능)](https://www.br-automation.com/en-gb/downloads/software/automation-netpvi/pvi-development-setup-1/)

기존 설치에 UIF가 없을 경우 해당 버전과 회사 승인 여부를 확인해 개발 패키지/샘플을 확보한다. 기존 AS/PVI 환경을 임의로 업데이트하지 않는다. 라이선스와 보안 제약 때문에 SDK 사용이 불가능하다면 원시 규격의 공식 확보 여부를 검토하고, 불확실한 바이너리 명령으로 실제 장비를 시험하지 않는다.

## 단계별 합격 기준

| 단계 | 기준 | 현재 |
|---|---|---|
| M1-B0 | 로컬 C# 빌드 및 루프백 수신, 송신 없음 확인 | 사용자 테스트 성공; 대상 TCP 접속 2 ms |
| M1-B1 | 기존 설치에서 UIF 헤더·샘플·호환 네이티브 바이너리 확인 | 이름 기반 탐색에서 UIF 후보 미발견(한도 도달); 직접 규격 관찰 경로 병행 |
| M1-B2 | ABI와 런타임 버전 확인, 제조사 읽기 샘플 접속 성공 | 미구현 |
| M1-B3 | C# 어댑터로 승인된 단일 변수를 읽고 AS Watch 값과 비교 | 미구현 |
| M1-B4 | 동일 변수의 값 변화·자료형·타임스탬프 일치 검증 | 미구현 |
| M1-B5 | Module/Task/Global/Local 목록 및 구조체·배열 확장 | 미구현 |

M1-B3 이전에는 HMI 및 렌더링을 구현하지 않는다. M1-B2~B5는 미확인 ABI를 추측해 호출하지 않으며 읽기 전용 경로만 적용한다.

## 파일

- `Program.cs`: CLI 인수 검증, TCP 수신 전용 Transport, SDK 파일 후보 분류, 루프백 테스트. 소스 한 개로 컴파일할 수 있도록 초기 구성.
- `build.cmd`: 기존 Framework csc 컴파일 및 테스트 실행.
- `.gitignore`: 로컬 실행물과 통신 덤프의 추적 제한.

검증 환경: 사용자 Windows 터미널에서 기존 Program.cs 빌드, 루프백 자체 테스트, 테스트 대상 TCP 연결 성공을 보고했다. 신규 AnslTrace.cs는 작성 환경에 C# 컴파일러가 없어 아직 실행하지 않았다. ANSL 세션/변수 조회는 미구현이며 실제 장비에 임의의 요청을 송신하지 않았다.
