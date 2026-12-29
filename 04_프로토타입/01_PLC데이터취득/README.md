# PLC Reader — M1-A

**읽기 전용 연결 및 단일 글로벌 변수 읽기 실험 코드.** 현장 장비에서 컴파일/통신 검증 전이다. 화면·DB·웹·실시간 제어는 이 단계 범위가 아니다.

## 준비

- Windows, .NET Framework C# 컴파일러(csc.exe), 정상 설치 및 사용 권한이 있는 B&R PVI Runtime/Development.
- 이미 설치된 **BR.AN.PviServices.dll**의 실제 경로. 네이티브 PVI 라이브러리와 프로세스 비트수 일치 여부 확인.
- 승인된 시험 대상 및 읽을 수 있는 글로벌 변수의 정확한 이름. 실제 변수명을 공개 저장소에 넣지 않는다.

## 실행 (PowerShell)

이 폴더에서 실행한다. 사내 실행 정책을 준수하고 차단 시 관리자/보안 담당자와 협의한다.

```powershell
# 설치된 DLL 경로를 직접 입력하여 빌드 (x86/x64 선택)
.\build.ps1 -PviDll "C:\path\to\BR.AN.PviServices.dll" -Platform x86
# 도움말 / NIC 확인 / 모의 읽기
.\bin\VhnReader.exe --help
.\bin\VhnReader.exe --list-adapters
.\bin\VhnReader.exe --self-test
.\bin\VhnReader.exe --mock --var DemoCounter
# 실제 TCP 진단 (예시 주소는 문서용, 승인된 주소로 교체)
.\bin\VhnReader.exe --ip 192.0.2.10 --port 11169 --diagnose
# PVI CPU 연결만 확인
.\bin\VhnReader.exe --ip 192.0.2.10 --port 11169 --timeout-ms 5000
# 실제 변수 읽기 (주소 및 태그 교체)
.\bin\VhnReader.exe --ip 192.0.2.10 --var ExampleGlobal --save-settings
# 저장한 설정(IP/포트/타임아웃) 재사용
.\bin\VhnReader.exe --var ExampleGlobal
```

PVI SDK 없이 옵션 파서 및 모의 모드만 빌드: `.\build.ps1 -MockOnly`. 이 빌드는 실제 PLC 연결을 명시적으로 거부한다.

- 실행 파일 옆 `settings.local`에 IP/포트/타임아웃만 저장한다. 변수는 매번 입력. 설정 파일은 Git에서 제외한다.
- `--timeout-ms`는 각 비동기 응답 대기 한도이며 전체 실행 시간 보장값이 아니다.
- `--diagnose`는 지정 IP/포트에만 TCP 접속을 시도한다. 성공은 PVI 접속 성공이 아니다.
- 비표준 포트 입력은 진단에서는 사용하지만 실 PVI 모드는 11169만 지원한다. 설치된 API 확인 후 확장한다.
- PVI 연결의 Service, CPU, Variable 단계와 ValueRead 수신 상태를 별도로 표시한다. 수신 값은 로컬 콘솔 표시만 하며 파일로 내보내지 않는다.
- SDK DLL은 설치 사본을 로컬 빌드 디렉터리에 둔다. 배포/커밋하지 않는다. 네이티브 DLL 미발견 오류가 나면 승인된 설치 환경과 비트수를 확인한다.
- Ctrl+C는 프로세스 종료가 될 수 있으므로 정상 종료 확인은 우선 완료 또는 타임아웃을 이용한다.

## 검증 체크리스트

| 항목 | 상태 |
|---|---|
| 소스 및 요구사항 작성 | 작성 |
| Mock/self-test 실행 | Windows 컴파일 후 확인 필요 |
| 실제 DLL 참조 컴파일 | 미검증 |
| TCP 진단 | 미검증 |
| CPU Connected | 미검증 |
| 글로벌 ValueRead 및 AS Watch 비교 | 미검증 |
| 틀린 태그, 연결 실패, 타임아웃 | 미검증 |
| 연결 해제 및 PVI 리소스 정리 | 미검증 |

실장비에서 발견한 오류 코드는 로컬에서 확인하고 공개 공유 전 내부 정보 삭제. 정상 운전 중인 설비를 검증 대상으로 임의 선택하지 않는다.

## 다음 단계

M1-A 합격 후 태스크별 변수 탐색·다중 변수 읽기·연속 취득, 수신 시각 및 상태 관리 추가. 이후 [데이터 사전](../../02_상세명세/data_dictionary.md)과 연결한다.
