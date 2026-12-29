# PLC 태그 매핑 및 확인 방법

상태: Draft / Rev.0

## 1. 목적

표준 데이터 사전의 논리 키와 실제 PLC 변수(또는 신규로 생성할 공개 데이터 인터페이스)를 매핑한다. 참조 장비에서 읽을 수 있는 변수와 신규 시험기에 필요한 변수는 구분한다.

## 2. 현재 확인된 사실

- 참조 환경의 네트워크 및 진단 정보 조회가 가능했다.
- PVI Runtime·.NET API 클래스는 존재 확인했다.
- ANSL TCP 접속만 성공했다.
- 실제 PVI 세션 연결, 태스크별 변수 목록, 변수 값·자료형, 구독 및 센서 대응은 미검증이다.

따라서 현재 실제 PLC 태그 매핑의 확정 건수는 0이다. 아래는 검증용 항목이며 모두 TBD로 유지한다.

## 3. 매핑 템플릿

| 논리 ID | 표준 논리 키 | 실제 태스크/스코프 | 실제 태그 | 원시 자료형 | I/O 또는 연산 원천 | 단위·스케일 | 읽기 검증 | 상태 |
|---|---|---|---|---|---|---|---|---|
| PV-01 | testPressure | TBD | TBD | TBD | TBD | bar / TBD | 미검증 | TBD |
| PV-02 | supplyPressure | TBD | TBD | TBD | TBD | bar / TBD | 미검증 | TBD |
| PV-03 | oilTemperature | TBD | TBD | TBD | TBD | °C / TBD | 미검증 | TBD |
| FB-01 | motorRunning | TBD | TBD | TBD | TBD | TBD | 미검증 | TBD |
| FB-02 | motorFault | TBD | TBD | TBD | TBD | TBD | 미검증 | TBD |
| CMD-01 | pumpRunCommand | TBD | TBD | TBD | TBD | TBD | 미검증 | TBD |
| STAT-01 | testState | TBD | TBD | TBD | TBD | TBD | 미검증 | TBD |
| STAT-04 | testElapsedTime | TBD | TBD | TBD | TBD | ms / TBD | 미검증 | TBD |
| STAT-09 | completedCycleCount | TBD | TBD | TBD | TBD | count / TBD | 미검증 | TBD |
| CYC-05 | cyclePeakPressure | TBD | TBD | TBD | TBD | bar / TBD | 미검증 | TBD |

## 4. 현장 조사 기준

각 채널에 대해 장치·태스크·스코프·변수 이름·자료형·접근 권한·I/O/연산 원천·센서 범위(공학 단위)·스케일·읽기 주기·품질 판정·확인 일시와 근거를 기록한다.

- Step 1: 승인된 참조 PLC에서 읽기 전용 PVI 세션 연결.
- Step 2: 허용된 범위의 변수 목록 및 자료형 확인. 먼저 알려진 안전한 읽기 대상 태그로 검증.
- Step 3: Automation Studio Watch와 같은 변수의 값을 대조.
- Step 4: 기존 AS 프로젝트의 변수 선언과 I/O Mapping, 제어 코드 또는 승인 명세에서 원천 확인.
- Step 5: 센서 실측값, 실제 장치 피드백, 출력 명령, 가공값, 설정값을 구분하여 매핑.
- Step 6: 신규 시험기 요구 데이터와 비교해 재사용 가능한 태그, 신규 태그, 미지원 항목을 결정.
- Step 7: 데이터 취득 주기와 품질·재접속·누락 검증 결과 기록.

변수에 접근했다는 사실만으로 물리 센서의 위치·교정·단위·제어 목적까지 증명된 것은 아니다. 기존 애플리케이션의 이름 및 실제 맵핑은 승인된 내부 문서에서 관리한다.

## 5. 공개 저장소 데이터 원칙

이 템플릿에는 실제 장비 IP, 실제 내부 변수 경로, 주소, 파일, 인증 정보, 측정 로그를 기록하지 않는다. 승인된 내부 로컬 설정 파일 및 데이터 관리 절차를 사용한다. 프로토타입은 읽기 전용이며 기존 제어값을 변경하지 않는다.
