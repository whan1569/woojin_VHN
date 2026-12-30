# Codex 작업지시서 — HMI 연동 변수 조사
Rev.0 / 2026-12-30

현재 열린 VHN Automation Studio 프로젝트에서 외부 HMI 개발에 필요한 변수 정보를 조사하라.

참고: https://github.com/whan1569/woojin_VHN 의 02_상세명세/vhn_data_requirements_rev0.md (105개 후보) 및 data_dictionary.md. 참고 문서에 접근할 수 없으면 담당자에게 로컬 사본을 요청하라.

1. 실제 변수 선언과 필요한 최소 사용 코드를 확인하여 요구사항 후보와 대응시킨다.
2. 프로젝트 루트에 VHN_HMI_Variable_List.csv를 UTF-8로 작성한다.
3. 열: LogicalName, PLCVariableName, DataType, Description, Unit, ProposedAccess, Status, Evidence.
4. 실제 변수명은 구조체 및 태스크 범위를 포함한 전체 경로로 기록한다. Evidence에는 선언 파일 및 라인을 기록한다.
5. 상태는 FOUND, PARTIAL, DERIVED, NEW, PC_ONLY, TBD로 분류한다. 확인되지 않은 변수명, 타입, 단위는 추정하지 않는다. 미확정 항목도 행을 유지한다.
6. 권장 외부 접근은 기본 ReadOnly로 기록하며 설정/명령은 WriteReview(승인 전 쓰기 불가)로 구분한다. 현재 실제 통신 권한과 혼동하지 않는다.
7. 기존 데이터 사전에만 있는 항목은 추가 후보로 표시한다.
8. 완료 후 상태별 개수와 담당자 확인 필요 항목을 요약한다.

이번에는 전체 제어 로직 분석, 통신 주소 신규 할당, 소스 수정, PLC 다운로드, 장비 운전, 실제 쓰기 시험을 수행하지 않는다. 결과는 PLC 담당자 검토 후 사내 승인된 경로로 전달하며 공개 GitHub에 실제 내부 변수나 소스를 업로드하지 않는다.
