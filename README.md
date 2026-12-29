# VHN Hydraulic Test System

유압 실린더의 자동 반복 시험, 계측 데이터 수집 및 시험 결과 관리 시스템을 위한 개발·검증 프로젝트.

> 상태: 요구사항 정의 단계 (Draft, 2026-12-29). 이 저장소는 공개 가능한 일반화된 설계 자료만 관리하며, 실제 설비에 대한 제작·운전 승인 문서가 아니다.

## 개발 절차

1. **Requirements** — 시험 목적, 기능, 제약, 미확정 사양 정의
2. **Specification** — 입력·출력·상태·데이터·인터페이스·검증 기준 구체화
3. **Design** — 제어 및 모니터링 아키텍처, 기술 선택의 근거
4. **Prototype** — 통신 연결, 데이터 취득, 시뮬레이션, 렌더링의 개념검증
5. **Implementation** — 확정된 명세 기반 구현
6. **Verification** — 요구사항별 시험, 안전 검증 및 변경 이력 관리

## 요구사항 문서

- [프로젝트 범위와 문서 상태](01_requirements/project_scope.md)
- [기능 요구사항](01_requirements/functional_requirements.md)
- [비기능 및 안전 요구사항](01_requirements/nonfunctional_and_safety_requirements.md)
- [확인된 기술 검증 결과](01_requirements/confirmed_findings.md)
- [미확정 항목 및 협의 사항](01_requirements/open_questions.md)
- [요구사항 구체화 및 프로토타입 추적표](01_requirements/traceability.md)

## 설계 원칙

- 실시간 설비 제어와 독립 안전회로를 PC 모니터링에서 분리한다.
- 실측 데이터, PLC 가공 데이터, 설정값 및 작업자 판정을 구분한다.
- 통신과 UI 렌더링을 분리한다. 데이터 수집 유효성을 표시한다.
- 별도 외부 서버가 없는 로컬 모니터링을 우선 검토한다.
- 실제 제어 방식과 수치 조건을 확정하기 전에는 운전 가능한 제어 코드를 적용하지 않는다.

## 공개 저장소 범위

사내 원본 명세서·도면·소스·바이너리·장비 식별 정보·망 구성·인증 정보·실제 고객/시험 데이터는 포함하지 않는다. 실제 설비 사양과 검증 원자료는 승인된 내부 저장소에서만 관리한다. 제3자 런타임 및 SDK는 재배포하지 않는다.
