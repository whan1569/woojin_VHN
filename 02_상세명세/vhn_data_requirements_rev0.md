# VHN 데이터 요구사항 및 인터페이스 설계 방향

Rev.0 / 2026-12-30 / Draft

## 목적 및 기존 명세와의 관계

기존 PLC TCP 직접 읽기 PoC에서 확인한 사전 매핑 방식에 근거하여 신규 VHN 시험장비의 데이터 요구를 먼저 정의한다. 아래 105개는 설계 후보이며 실제 PLC 변수 선언이나 확정 주소표가 아니다. 기존 [데이터 사전](data_dictionary.md)의 ID, 논리명, 관측 전용 정책 및 유효성 정의를 유지한다. 본 문서는 이를 대체하지 않는 기능별 후보 목록이며 중복 항목은 상세 설계에서 통합한다. 기존 사전에만 존재하는 유면, 방호, 밸브 피드백, 누유 계측, 데이터 품질 등도 삭제하지 않는다.

## 관리 주체 및 접근 정책

| 분류 | PLC | PC | DB |
|---|---|---|---|
| CFG | 승인된 설정 원본 | 입력 후보 및 표시 | 설정 스냅샷 |
| CMD | 요청 검증 및 실행 | 조건부 요청 | 명령 이력 |
| STAT/ACT | 원본 | 표시 및 분석 | 상태/계측 이력 |
| RESULT | 사이클 집계 | 종합 판정 | 결과 |
| ALARM | 안전 상태 및 알람 원본 | 표시 | 발생/해제 이력 |
| DIAG | 진단 원본 | 표시 | 선택 저장 |
| INFO | 필요한 식별자만 공유 | 원본 | 세션 이력 |
| COMM | 통신 상태 | 통신 상태 | 오류 이력 |

초기 범위는 읽기 전용이다. PC 원격 운전 및 설정 쓰기는 승인 전까지 비활성화한다. CMD 후보는 기능 검토용이며 원격 제어 허용을 뜻하지 않는다. 물리 출력, 인터록, 안전 한계는 외부 직접 쓰기 대상에서 제외한다. PLC 제어 및 독립 안전회로는 PC 연결에 의존하지 않는다. 통신 단절 시 운전 정책은 위험성 평가 후 확정한다.

## CFG — 시험 설정

기본 관리 주체: PLC

| 후보 변수명 | 후보 타입 | 단위 |
|---|---|---|
| TargetPressure | REAL | bar |
| PressureUpperLimit | REAL | bar |
| PressureLowerLimit | REAL | bar |
| HoldTime | UDINT | ms |
| ForwardTimeout | UDINT | ms |
| BoostTimeout | UDINT | ms |
| DecompressTimeout | UDINT | ms |
| BackwardTimeout | UDINT | ms |
| ResidualPressureLimit | REAL | bar |
| TargetCycleCount | UDINT | 회 |
| TargetTestTime | UDINT | s |
| TestEndMode | USINT | enum |
| OilTempUpperLimit | REAL | °C |

## CMD — 운전 요청

기본 관리 주체: PC→PLC (조건부)

| 후보 변수명 | 후보 타입 | 단위 |
|---|---|---|
| StartRequest | BOOL | — |
| StopRequest | BOOL | — |
| ResetRequest | BOOL | — |
| ModeRequest | USINT | — |
| PumpStartRequest | BOOL | — |
| PumpStopRequest | BOOL | — |
| ForwardRequest | BOOL | — |
| BackwardRequest | BOOL | — |
| CommandID | UDINT | — |

## STAT — 장비 상태

기본 관리 주체: PLC

| 후보 변수명 | 후보 타입 | 단위 |
|---|---|---|
| MachineReady | BOOL | — |
| MachineRunning | BOOL | — |
| TestRunning | BOOL | — |
| TestCompleted | BOOL | — |
| ActualMode | USINT | — |
| SequenceStep | UINT | — |
| PumpRunning | BOOL | — |
| MotorReady | BOOL | — |
| MotorRunning | BOOL | — |
| ForwardPosition | BOOL | — |
| BackwardPosition | BOOL | — |
| PressureReached | BOOL | — |
| CoolingRunning | BOOL | — |
| CommandAckID | UDINT | — |
| CommandResult | UINT | — |

## ACT — 실시간 계측

기본 관리 주체: PLC

| 후보 변수명 | 후보 타입 | 단위 |
|---|---|---|
| ActualBoostPressure | REAL | bar |
| ActualSupplyPressure | REAL | bar |
| ActualOilTemperature | REAL | °C |
| ActualMotorSpeed | REAL | rpm |
| ActualMotorCurrent | REAL | A |
| ActualMotorTorque | REAL | % |
| ActualFlowRate | REAL | L/min |
| ActualCylinderPosition | REAL | mm |
| ElapsedTestTime | UDINT | ms |
| ElapsedStepTime | UDINT | ms |
| ElapsedHoldTime | UDINT | ms |
| ActualCycleCount | UDINT | 회 |

## RESULT — 시험 결과

기본 관리 주체: PLC/PC

| 후보 변수명 | 후보 타입 | 단위 |
|---|---|---|
| CycleMaxPressure | REAL | bar |
| CycleMinHoldPressure | REAL | bar |
| HoldStartPressure | REAL | bar |
| HoldEndPressure | REAL | bar |
| PressureDrop | REAL | bar |
| PressureDropRate | REAL | bar/s |
| PressureRiseTime | UDINT | ms |
| ActualHoldTime | UDINT | ms |
| ActualForwardTime | UDINT | ms |
| ActualBackwardTime | UDINT | ms |
| ActualCycleTime | UDINT | ms |
| TotalCycleCount | UDINT | 회 |
| PassCycleCount | UDINT | 회 |
| FailCycleCount | UDINT | 회 |
| TestResult | USINT | — |
| TestEndReason | UINT | — |

## ALARM — 알람 및 안전

기본 관리 주체: PLC

| 후보 변수명 | 후보 타입 | 단위 |
|---|---|---|
| EmergencyStopActive | BOOL | — |
| SafetyCircuitReady | BOOL | — |
| MotorFault | BOOL | — |
| OverPressureAlarm | BOOL | — |
| UnderPressureAlarm | BOOL | — |
| OilOverTempAlarm | BOOL | — |
| PressureSensorFault | BOOL | — |
| ForwardTimeoutAlarm | BOOL | — |
| BoostTimeoutAlarm | BOOL | — |
| BackwardTimeoutAlarm | BOOL | — |
| DecompressTimeoutAlarm | BOOL | — |
| CommunicationLost | BOOL | — |
| ActiveAlarmCode | UINT | — |
| AlarmBitmask | UDINT | — |

## DIAG — 진단

기본 관리 주체: PLC

| 후보 변수명 | 후보 타입 | 단위 |
|---|---|---|
| SystemUptime | UDINT | s |
| PLCScanTime | UDINT | TBD |
| CPULoad | REAL | % |
| CPUTemperature | REAL | °C |
| DigitalInputMask | UDINT | — |
| DigitalOutputMask | UDINT | — |
| PressureRawValue | DINT | — |
| TemperatureRawValue | DINT | — |

## INFO — 시험 식별

기본 관리 주체: PC/DB

| 후보 변수명 | 후보 타입 | 단위 |
|---|---|---|
| TestID | STRING | — |
| CylinderSerialNo | STRING | — |
| CylinderModel | STRING | — |
| OperatorID | STRING | — |
| TestStartTime | DATETIME | — |
| TestEndTime | DATETIME | — |
| LeakInspectionResult | ENUM | — |
| InspectionComment | STRING | — |
| SoftwareVersion | STRING | — |
| RecipeID | STRING | — |

## COMM — 통신 관리

기본 관리 주체: PLC/PC

| 후보 변수명 | 후보 타입 | 단위 |
|---|---|---|
| ProtocolVersion | UINT | — |
| MapVersion | UINT | — |
| PLCHeartbeat | UDINT | — |
| PCHeartbeat | UDINT | — |
| DataSequenceID | UDINT | — |
| ConnectedClientCount | UINT | — |
| CommunicationErrorCount | UDINT | — |
| LastCommunicationError | UINT | — |

## 상세 데이터 사전 확정 규칙

각 항목에 고유 ID, 설명, 실제 선언 위치, 타입/폭/부호, 단위, 기본값, 허용 범위, RETAIN, 생성 주체, 소비 주체, 읽기/쓰기 권한, 갱신 주기, 이력 저장 여부, 주소, 워드 순서, 유효 조건, 오류 처리 및 검증 방법을 정의한다. 미확정 항목은 TBD로 유지한다. 주소는 자료형 및 접근 정책 확정 후 할당한다.

- TargetPressure는 우선 목표 감시 기준이며 능동 압력 제어 지령이 아니다. 시험 판정 상하한과 독립 과압 보호 한계를 분리한다.
- RPM, 토크, 전류, 유량, 위치 및 실제 운전 피드백은 센서/구동계 지원 확인이 필요하다. 명령 상태를 실제 피드백으로 표시하지 않는다.
- 압력 강하량은 유지 시작 압력 - 종료 압력, 강하율은 유효 유지 시간으로 나눈 값이다. 압력 보상, 유온, 회로 상태, 드레인 검사와 함께 평가하며 단독 누유 판정 기준으로 사용하지 않는다.
- 정상 완료, 중단, 이상 종료와 품질 합격/불합격을 구분한다. 판정 기준은 별도 승인한다.
- 시험 시작 시 설정 스냅샷을 고정한다. 시간 단위는 기존 사전의 ms 기준과 통합 시 정규화한다. PC 시각과 PLC 시각을 구분한다.
- 명령 ID/응답 ID, 버전, 데이터 일련번호는 향후 인터페이스 후보이며 중복 실행 방지와 일관된 스냅샷 정책을 설계한다.
- 갱신 주기, 수집 주기, 통신 타임아웃, 저장 주기는 성능 검증 후 결정한다. 누락/오래된 데이터는 정상값과 구분한다.

## 구조 및 개발 순서

PLC 제어 로직 → 기능별 내부 구조체(CFG/CMD/STAT/ACT/RESULT/ALARM/DIAG/INFO/COMM) → 통신용 명시적 매핑 및 권한 검증 → PC 통신 엔진/캐시 → HMI 및 SQLite.

1. 후보 요구사항 유지 및 실제 I/O 대조
2. 기존 데이터 사전과 ID/이름/단위 통합
3. 자료형, 범위, 생성 주체 및 접근 권한 확정
4. PLC 구조체 및 통신 매핑 명세 확정
5. 읽기 전용 서버/클라이언트 구현 및 검증
6. HMI, 트렌드, 이력 저장 통합
7. 승인된 경우에 한해 설정 쓰기 및 명령 처리 별도 검증

기존 장비 읽기 PoC는 완료되었으나 신규 VHN 서버, 쓰기 기능, 안전 정책, 장시간 안정성 및 실제 센서 구성은 미검증이다. 공개 저장소에는 실제 장비 IP, 사내 원본 태그 및 소스를 포함하지 않는다.
