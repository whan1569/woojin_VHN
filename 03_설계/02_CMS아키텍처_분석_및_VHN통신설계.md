# 기존 CMS 아키텍처 분석 및 VHN 통신 설계 방향

작성일: 2026-12-30 | Rev.0 | 분석 및 설계 제안 (미구현)

## 1. 목적과 근거

기존 설비의 통신 구현을 조사하여 VHN 전용 PC HMI와 PLC 간 인터페이스에 필요한 기능만 식별한다. 기존 전체 모듈 이식이 아니라, 제조사 통신 라이브러리와 표준 프로토콜을 활용한 독립 구현을 목표로 한다.

- 실측 근거: [PLC TCP 직접통신 기술검증](../06_검증/01_PLC_TCP직접통신_기술검증.md), [콘솔 증거](../06_검증/02_PLC통신_실측_콘솔증거.md).
- 기존 시험 대상에서 Modbus TCP 연결, 정상 읽기 응답, 시간 데이터 반복 취득을 확인했다. 이는 VHN 신규 서버의 구현 또는 검증 완료를 뜻하지 않는다.
- 기존 CMS 구현 분석은 제공된 소스의 정적 검토 결과이다. 원본 소스, 실제 내부 변수명 및 주소표, 장비 식별값은 본 문서에 포함하지 않는다.
- [이전 통신 아키텍처 검토](01_통신아키텍처_검토.md)는 탐색 단계의 기록이다. 이후 실측에 따라 본 문서는 Modbus TCP를 1차 구현 후보로 우선한다.

## 2. 기존 구조 (AS-IS)

```mermaid
flowchart TD
  PC[외부 클라이언트] <-->|TCP| S[소켓 및 연결 관리]
  S <--> M[Modbus TCP 처리]
  S <--> C[자체 프로토콜 처리]
  M <--> A[레지스터 매핑]
  C <--> B[별도 매핑 및 데이터 변환]
  A <--> P[PLC 데이터]
  B <--> P
```

| 계층 | 역할 | VHN 적용 판단 |
|---|---|---|
| TCP 연결 | 포트 개방, 접속 수락, 수신, 송신, 접속 종료 | 필요 |
| 프로토콜 | 패킷 해석, 요청 분류, 응답 및 오류 생성 | 표준 Modbus TCP 읽기 우선 |
| 변수 매핑 | 통신 주소와 PLC 데이터의 연결 | 필요, 전용 소규모 테이블로 재설계 |
| 자료형 및 단위 | 정수/실수 변환, 스케일, 단위 | 필요한 항목의 형식만 명시 |
| 기존 설비 전용 데이터 | 모델별 생산/공정 데이터와 설정 처리 | 대상 외 |
| 복수 모드 및 자체 규격 | 다른 통신 방식과 모델 지원 | 초기 범위 제외 |

기존 CMS의 다양한 기능은 기존 설비 요구에 따른 것으로, 구조 전체의 품질 판단은 하지 않는다. 신규 시험기에는 해당 복잡성이 필수적이지 않다.

## 3. AsTCP 함수 체크리스트

아래 파라미터는 기존 호출 형태의 정적 관찰을 정리한 것이며, 대상 버전의 정확한 시그니처와 동작은 설치된 공식 도움말로 대조한다.

| 함수 | 주요 입력 | 주요 출력 | 적용 |
|---|---|---|---|
| TcpOpen | enable, pIfAddr, port, options | ident, status | 필수 |
| TcpServer | enable, ident, backlog, pIpAddr | identclnt, status | 필수 |
| TcpRecv | enable, ident, pData, datamax, flags | recvlen, status | 필수 |
| TcpSend | enable, ident, pData, datalen, flags | status | 필수 |
| TcpClose | enable, ident, how | status | 필수 |
| TcpIoctl | enable, ident, ioctl, pData, datalen | status | 소켓 옵션 필요 시 |

리스너 ident와 접속된 클라이언트 ident는 별도 관리한다. 성공(0), ERR_FUB_BUSY, tcpERR_NO_DATA, tcpERR_NOT_CONNECTED 등 상태값을 분리하되, 정확한 수치와 상태 전이 조건은 버전별 도움말 및 시험으로 확인한다. 각 FB 자체 status를 기록한다.

## 4. 신규 구조 (TO-BE, 제안)

```mermaid
flowchart LR
  subgraph PC[독립 PC HMI]
    UI[화면/트렌드] --> DP[Data Provider]
    DP --> CL[Modbus TCP Client]
    DP --> DB[시험 이력 저장]
    CFG[접속 및 데이터 설정] --> CL
    CFG --> DP
  end
  CL <-->|Ethernet / Modbus TCP| TCP
  subgraph PLC[PLC]
    TCP[AsTCP 연결 관리] <--> MB[Modbus TCP Handler]
    MB <--> MAP[읽기 전용 Register Map]
    MAP <--> SNAP[시험 데이터 Snapshot]
    CTRL[독립 시퀀스 및 센서 처리] --> SNAP
  end
```

Config는 설정 데이터이며 연결의 실행 상태와 분리한다. PLC 설정과 PC 설정은 주소 계약으로 일치시키되 물리적으로 같은 파일을 공유할 필요는 없다. PLC의 독립 운전 및 안전 기능은 통신 모듈로 이동하지 않는다.

| 신규 논리 모듈 (가칭) | 책임 |
|---|---|
| 통신 설정 | 바인딩 인터페이스, 포트, 활성화, 연결 정책 |
| TCP 서버 | 소켓 수명, 연결 상태, 제한된 버퍼, 타임아웃, 재접속 |
| Modbus 처리 | MBAP 프레임, FC03 읽기, 길이/범위 검증, 예외 응답 |
| 레지스터 맵 | 승인된 변수만 노출, 주소/길이/형식/단위/접근 속성 |
| 데이터 스냅샷 | 일관된 시험 데이터 복사, 데이터 갱신 상태 |
| PC 클라이언트 | IP/포트 설정, 조회, 응답 검증, 연결 품질 |
| PC 데이터 처리 | 형 변환, 샘플 시간, 트렌드, 저장 및 조회 |

실제 소스 파일 수는 개발 단계에서 결정한다. 초기에는 설정과 연결 실행을 분리하고 나머지는 책임별 함수로 구성해도 된다. PLC측 및 PC측 스케일링 중복 적용을 방지하며, 기본 wire 형식과 레지스터 순서를 계약으로 정의한다.

## 5. PLC 통신 상태 머신

```mermaid
stateDiagram-v2
  [*] --> Init
  Init --> Open
  Open --> Accept: listen socket ready
  Accept --> Receive: client accepted
  Receive --> Process: complete request
  Process --> Send: response ready
  Send --> Receive: send complete
  Receive --> CloseClient: disconnect or error
  Send --> CloseClient: error
  CloseClient --> Accept: listener valid
  Open --> Recover: listener error
  Accept --> Recover: listener error
  CloseClient --> Recover: listener invalid
  Recover --> Open: cleanup and bounded backoff
```

- TCP는 바이트 스트림이므로 패킷 수신 한 번을 요청 하나로 가정하지 않는다. 분할/병합 요청을 길이 기반으로 처리한다.
- 초기에는 1개 클라이언트, 고정 크기 버퍼, 제한된 작업량을 기준으로 시험한다.
- 잘못된 요청의 처리와 접속 종료/재연결을 검증한다. PLC 주기 작업을 블로킹하거나 무한 재시도하지 않는다.
- 버전별 FB reset/enable 조건, 송신 완료/부분 송신 처리, 소켓 종료 모드는 공식 도움말과 실측으로 확정한다.

## 6. 적용 기술 선정

| 영역 | 우선안 | 이유 |
|---|---|---|
| PLC 실행 | 기존 대상 AS/AR + ANSI C | 기존 개발 환경에 맞춤 |
| PLC 통신 | AsTCP | 기존 구현에서 호출 확인 |
| 데이터 계약 | Modbus TCP FC03, 승인된 전용 주소 맵 | 기존 설비에서 읽기 실측 성공, 표준 클라이언트 사용 가능 |
| PC | C#/.NET 독립 실행형 | 기존 프로토타입 및 Windows 환경 활용 |
| PC 연결 | TcpClient 또는 검증된 Modbus 라이브러리 | 외부 통신 서비스 없이 구현 가능 |
| HMI | WPF 후보 | 조회 검증 이후 확정 |
| 이력 | SQLite/CSV 후보 | 로컬 저장, 추가 PC 서버 불필요 |

Modbus TCP 자체는 일반적으로 인증·암호화 기능을 제공하지 않으므로 승인된 전용망과 접근 제한을 전제로 하며 인터넷 공개는 제외한다. 사용자 인증/보안 요구에 따라 최종 통신 기술은 재평가한다.

## 7. 개발 순서 및 완료 조건

1. 기존 대상에서 확인한 통신 함수의 버전별 도움말 대조.
2. 격리된 시험 환경에서 최소 AsTCP 서버 연결 및 무해한 고정 데이터 왕복 시험.
3. 승인된 테스트용 레지스터 1개로 FC03 읽기/오류 응답 및 재접속 검증.
4. VHN 실제 소스 조사 결과를 바탕으로 데이터 계약 확정 및 읽기 전용 매핑. 주소, 타입, 단위, 스케일, 갱신 조건, 데이터 품질, 접근 정책 명시.
5. PC에서 복수 변수 취득 및 기록, 통신 단절/복구 및 PLC 주기 부하 측정.
6. HMI 화면 기능 구현. 설정 변경은 별도 승인 및 검증 후 출력과 무관한 테스트 변수부터 검토.

설정 변경 및 원격 운전 명령은 1차 읽기 프로토타입에서 제공하지 않는다. 임의 PLC 메모리 쓰기 및 실제 물리 출력 제어를 통신에 직접 연결하지 않는다.

## 8. 미확정 사항

- 실제 VHN 프로젝트의 CPU/AR/AsTCP 버전과 설치된 라이브러리 지원 조건
- 실제 VHN 변수 조사 및 확정 주소 맵
- PLC scan time/데이터 갱신 주기/PC 조회 주기와 허용 부하
- 사용 가능한 포트, 네트워크 정책, 기존 서버와의 충돌 여부
- 스냅샷 일관성, 바이트/워드 순서, 타입/단위/스케일 검증
- 통신 장애 시 운전 정책, 현장 정지 및 안전회로의 독립성
- HMI 구현 기술과 이력 저장 기술의 최종 선정

현재 문서는 구현 승인도나 안전 검증 결과가 아닌 설계 후보이며 실제 신규 서버, 쓰기, VHN 실장비 연동은 미검증이다.
