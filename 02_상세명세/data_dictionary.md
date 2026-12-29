# 데이터 사전 — 논리 변수 후보

상태: Draft / Rev.0

이 문서의 영문 이름은 **표준 논리 인터페이스 후보**이며 실제 B&R 태그명이 아니다. 각 항목의 실제 주소·범위·지원 여부·스케일 및 타입은 미확정(TBD)이다. P1은 초기 모니터링 핵심 후보, P2는 진단·기능 확장 후보, P3는 조건부 적용이다. 이는 안전 기능의 중요도 순위가 아니다.

## 1. 실제 하드웨어에서 취득할 데이터

| ID | 논리명 | 입력 원천 | 단위 | 논리 타입 | 우선 | 확인 |
|---|---|---|---|---|---|---|
| AI-01 | testPressureRaw | 시험측 압력센서 AI 원시값 | count | integer | P1 | TBD |
| AI-02 | supplyPressureRaw | 공급측 압력센서 AI 원시값 | count | integer | P2 | TBD |
| AI-03 | oilTemperatureRaw | 유온센서 AI 원시값 | count | integer | P2 | TBD |
| AI-04 | cylinderPositionRaw | 위치센서 AI 또는 디지털 피드백 | count | integer | P3 | TBD |
| AI-05 | drainFlowRaw | 정량 누유 계측기(적용 시) | 장치 단위 | number | P3 | TBD |
| AI-06 | supplyFlowRaw | 유량 계측기(적용 시) | 장치 단위 | number | P3 | TBD |
| FB-01 | motorRunning | 실제 접점 또는 드라이브 운전 확인 | — | boolean | P1 | TBD |
| FB-02 | motorFault | 보호기기 또는 드라이브 이상 | — | boolean | P1 | TBD |
| FB-03 | safetyStatus | 독립 안전회로의 상태 피드백 | — | boolean/enum | P1 | TBD |
| FB-04 | forwardEnd | 실제 전진 완료 센서(적용 시) | — | boolean | P1 | TBD |
| FB-05 | backwardEnd | 실제 후퇴 완료 센서(적용 시) | — | boolean | P1 | TBD |
| FB-06 | lowOilLevel | 유면 스위치 | — | boolean | P2 | TBD |
| FB-07 | highOilTemperature | 유온 스위치 | — | boolean | P2 | TBD |
| FB-08 | coolerRunning | 실제 냉각기 피드백(적용 시) | — | boolean | P2 | TBD |
| FB-09 | guardStatus | 방호 관련 상태 피드백(적용 시) | — | boolean/enum | P1 | TBD |
| FB-10 | motorSpeed | 드라이브 속도 피드백(지원 시) | rpm | number | P3 | TBD |
| FB-11 | motorTorque | 드라이브 토크 피드백(지원 시) | Nm 또는 정격 대비 % | number | P3 | TBD |
| FB-12 | motorCurrent | 드라이브/계측기 전류 피드백 | A | number | P2 | TBD |
| FB-13 | driveReady | 드라이브 정상/기동 허가 피드백(지원 시) | — | boolean | P3 | TBD |
| FB-14 | valvePositionFeedback | 실제 밸브 위치 피드백(지원 시) | 장치 정의 | number/enum | P3 | TBD |

현장 START/STOP/RESET 및 모드·수동 조작 입력은 I/O 명세에서 별도로 정의한다. 센서가 존재하지 않을 경우 완료조건을 임의로 추정하거나 대체하지 않는다.

## 2. PLC 출력 명령 관측 항목

| ID | 논리명 | 원천 | 논리 타입 | 적용 |
|---|---|---|---|---|
| CMD-01 | pumpRunCommand | PLC 기동 명령 | boolean | 기본 검토 |
| CMD-02 | pressureLoadCommand | PLC 가압/언로딩 명령 | boolean | 회로 확인 |
| CMD-03 | forwardCommand | PLC 전진 명령 | boolean | 회로 확인 |
| CMD-04 | backwardCommand | PLC 후퇴 명령 | boolean | 회로 확인 |
| CMD-05 | coolerRunCommand | PLC 냉각 명령 | boolean | 회로 확인 |
| CMD-06 | decompressionCommand | 감압 명령이 필요한 경우 | boolean/enum | 회로 확인 |
| CMD-07 | motorSpeedSetpoint | 가변속 운전이 확정된 경우 | number | 조건부 |
| CMD-08 | pressureControlSetpoint | 능동 압력제어 확정 시 | number | 조건부 |
| CMD-09 | flowControlSetpoint | 능동 유량제어 확정 시 | number | 조건부 |

모든 CMD는 외부 HMI의 **읽기 전용 관측 후보**이다. 이 표는 출력 결선/작동 순서/제어 구현 지시가 아니며 원격 제어를 허용하지 않는다.

## 3. PLC 환산·가공 데이터

| ID | 논리명 | 원천 | 단위/타입 | 처리 정의 | 우선 |
|---|---|---|---|---|---|
| PV-01 | testPressure | AI-01 | bar / number | 교정된 시험압력 | P1 |
| PV-02 | supplyPressure | AI-02 | bar / number | 공급압력 환산 | P2 |
| PV-03 | oilTemperature | AI-03 | °C / number | 유온 환산 | P2 |
| PV-04 | cylinderPosition | AI-04 | mm / number | 위치 환산 | P3 |
| PV-05 | drainFlow | AI-05 | mL/min / number | 정량 계측 지원 시 | P3 |
| PV-06 | supplyFlow | AI-06 | L/min / number | 유량 환산 | P3 |
| PV-07 | testPressureValid | AI-01 및 진단 | boolean | 신호 유효성 판단 | P1 |
| PV-08 | testPressureFiltered | PV-01 | bar / number | 승인된 필터 적용 시, 원본과 분리 | P2 |
| PV-09 | pressureRate | PV-01 + 시각 | bar/s / number | 구간 정의 및 시간 유효성 확인 후 | P2 |
| PV-10 | measuredBoostRatio | PV-01, PV-02 | ratio / number | 양측 신호 유효·분모 유효 조건 필요 | P3 |
| PV-11 | pressureDeviation | PV-01, SET-01 | bar / number | 실측값 - 목표 감시값; 제어 출력 아님 | P1 |
| PV-12 | supplyPressureValid | AI-02 및 진단 | boolean | 신호 유효성 판단 | P2 |
| PV-13 | oilTemperatureValid | AI-03 및 진단 | boolean | 신호 유효성 판단 | P2 |

## 4. 시험 설정 데이터

| ID | 논리명 | 단위/타입 | 역할 | 상태 |
|---|---|---|---|---|
| SET-01 | targetMonitorPressure | bar / number | 목표 감시 기준. 능동 제어 지령과 분리 | TBD |
| SET-02 | pressureLowerLimit | bar / number | 시험 판정 하한 후보 | TBD |
| SET-03 | pressureUpperLimit | bar / number | 시험 판정 상한 후보; 독립 과압보호와 별개 | TBD |
| SET-04 | targetHoldTime | ms / integer | 목표 유지시간 | 잠정 요구, 수치 TBD |
| SET-05 | terminationMode | enum | 시간 또는 횟수 | 잠정 요구 |
| SET-06 | targetTestDuration | ms / integer | 전체 시험시간, 정지·중단 처리 정의 필요 | TBD |
| SET-07 | targetCycleCount | count / integer | 목표 사이클 | TBD |
| SET-08 | forwardTimeout | ms / integer | 전진 제한시간 | TBD |
| SET-09 | backwardTimeout | ms / integer | 후퇴 제한시간 | TBD |
| SET-10 | pressureReachTimeout | ms / integer | 압력 도달 제한시간 | TBD |
| SET-11 | decompressionTimeout | ms / integer | 감압 제한시간 | TBD |
| SET-12 | oilTemperatureLimit | °C / number | 합의된 감시 기준 | TBD |

실제 값 및 허용 범위는 내부 승인 사양으로만 관리한다. 시험 시작 시 설정 스냅샷을 고정하고 변경 적용·권한 정책을 별도 정의한다.

## 5. PLC 시퀀스 및 시험 상태 가공 데이터

| ID | 논리명 | 타입/단위 | 정의 |
|---|---|---|---|
| STAT-01 | testState | enum | 현재 운전 단계(대기/전진/증압/유지/감압/후퇴/종료/이상 등 후보) |
| STAT-02 | operatingMode | enum | 자동/수동 등 승인된 모드 |
| STAT-03 | testRunning | boolean | 시험이 진행 중인지 여부 |
| STAT-04 | testElapsedTime | ms / integer | 정의된 전체 시험 경과시간 |
| STAT-05 | stateElapsedTime | ms / integer | 현재 단계 경과시간 |
| STAT-06 | holdElapsedTime | ms / integer | 실제 유지 구간 경과시간 |
| STAT-07 | pressureReached | boolean | 합의된 압력 도달 기준 및 유효성 판단 |
| STAT-08 | pressureWithinRange | boolean | 설정 범위 판단 |
| STAT-09 | completedCycleCount | count / integer | 완료 사이클 수; 중단 사이클과 분리 |
| STAT-10 | testOperationResult | enum | 진행/완료/중단/이상; 품질 판정과 분리 |
| STAT-11 | terminationReason | enum/code | 정상·작업자 정지·이상 등 종료 원인 |
| STAT-12 | activeAlarmCount | count / integer | 활성 알람 수 |

## 6. 사이클 단위 PLC 집계 후보

| ID | 논리명 | 단위/타입 | 집계 구간 및 정의 |
|---|---|---|---|
| CYC-01 | cycleIndex | count / integer | 시험 세션 내 사이클 번호 |
| CYC-02 | cycleDuration | ms / integer | 사이클 시작~종료 |
| CYC-03 | forwardDuration | ms / integer | 전진 구간 |
| CYC-04 | pressureRiseTime | ms / integer | 증압 구간 시작~정의된 도달 조건 |
| CYC-05 | cyclePeakPressure | bar / number | 사이클 전체 유효 샘플 최대값 |
| CYC-06 | holdMinPressure | bar / number | HOLD 구간 유효 샘플 최소값 |
| CYC-07 | holdMaxPressure | bar / number | HOLD 구간 유효 샘플 최대값 |
| CYC-08 | holdAvgPressure | bar / number | HOLD 구간 유효 샘플 평균; 불규칙 수집 시 시간가중 여부 정의 |
| CYC-09 | holdPressureSpan | bar / number | HOLD 최대-최소 |
| CYC-10 | actualHoldTime | ms / integer | 정의된 실제 유지시간 |
| CYC-11 | decompressionDuration | ms / integer | 승인된 감압 완료 조건까지의 시간 |
| CYC-12 | backwardDuration | ms / integer | 후퇴 구간 |
| CYC-13 | cycleOperationResult | enum | 정상·중단·이상; 품질 판정 아님 |
| CYC-14 | validSampleCount | count / integer | 집계 대상 유효 샘플 수 |
| CYC-15 | missingSampleCount | count / integer 또는 null | 알려진 누락 수; 확인 불가하면 null |

유효 샘플 0개라면 압력 통계는 null로 표현한다. 중단된 사이클을 정상 완료로 간주하지 않는다.

## 7. 시험 세션·알람·검사 데이터 (PC 저장)

| ID | 논리명 | 발생/가공 주체 | 타입/단위 |
|---|---|---|---|
| SES-01 | testId | 세션 관리 | string |
| SES-02 | specimenId | 작업자/검사 시스템 | string |
| SES-03 | operatorId | 작업자/권한 시스템 | string |
| SES-04 | startedAt | PLC 시간 또는 정의된 기준 | datetime |
| SES-05 | endedAt | PLC 시간 또는 정의된 기준 | datetime |
| SES-06 | configSnapshot | 시험 시작 시 승인된 SET 복사 | object |
| SES-07 | successfulCycles | CYC 결과 집계 | count |
| SES-08 | failedCycles | CYC 결과 집계 | count |
| SES-09 | abortedCycles | CYC 결과 집계 | count |
| SES-10 | maxTestPressure | PLC 집계 또는 완전한 유효 시계열 | bar |
| SES-11 | maxOilTemperature | 유효 유온 데이터 집계 | °C |
| SES-12 | averageHoldPressure | 유효 유지 구간 집계; 가중 기준 명시 | bar |
| SES-13 | dataCompleteness | 수집기의 유실/유효성 확인 | enum/number |
| SES-14 | operationOutcome | PLC 시험 종료 결과 | enum |
| SES-15 | inspectionOutcome | 작업자 및 합의된 품질 기준 | enum |
| INS-01 | leakInspection | 작업자/정량 계측 확정 시 | enum |
| INS-02 | inspectionNote | 작업자 | string |
| EVT-01 | eventId | PLC 또는 수집기 | string |
| EVT-02 | alarmCode | PLC 알람 | code |
| EVT-03 | severity | 관련 알람 명세 | enum |
| EVT-04 | occurredAt | 정의된 발생 시각 | datetime |
| EVT-05 | clearedAt | 정의된 해제 시각 | datetime |
| EVT-06 | stateAtEvent | PLC 운전 단계 | enum |
| EVT-07 | cycleAtEvent | PLC 사이클 번호 | count |
| EVT-08 | pressureAtEvent | 연결 가능한 측정값 및 품질 | bar/null |

## 8. PC 렌더링 및 통신 품질 데이터

| ID | 논리명 | 가공 방식 |
|---|---|---|
| UI-01 | progressPercent | 종료 방식에 따라 경과시간/목표시간 또는 완료 횟수/목표 횟수. 유효한 분모 필요 |
| UI-02 | remainingTime | 시간 기준 시험의 남은 시간; 횟수 기준은 추정임을 명시 |
| UI-03 | cycleTrend | CYC 집계 레코드 시간 또는 사이클 순 조회 |
| UI-04 | pressureTrend | PressureSample 시계열; 누락 구간 표시 |
| COMM-01 | connectionState | 통신 세션 상태 |
| COMM-02 | sourceTime | PLC 측 시간정보(지원 시) |
| COMM-03 | sourceElapsedMs | PLC 측 경과시간(지원 시) |
| COMM-04 | receivedAtUtc | PC 실제 수신 시각 |
| COMM-05 | sequenceNumber | 샘플 또는 스냅샷 일련번호 |
| COMM-06 | dataQuality | 데이터 유효/오래됨/누락/미지원/모의 상태 |
| COMM-07 | origin | 실제 장치 또는 시뮬레이터 표시 |
| COMM-08 | schemaVersion | 인터페이스 버전 |

표의 숫자 타입은 시스템 간 논리 타입 후보이며 실제 IEC/C 타입 크기와 부호, 프로토콜 변환은 태그 매핑에서 확정한다.
