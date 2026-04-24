---

description: "Task list template for feature implementation"
---

# Tasks: [FEATURE NAME]

**Input**: Design documents from `/specs/[###-feature-name]/`
**Prerequisites**: plan.md (required), spec.md (required for user stories), research.md, data-model.md, contracts/

**Tests**: Unit, contract, and integration tests are REQUIRED whenever the feature affects domain
logic, MCP contracts, infrastructure, authentication, or tenant isolation. Performance validation
tasks are REQUIRED whenever the feature affects a user-facing or operationally significant path.

**Organization**: Tasks are grouped by user story to enable independent implementation and testing of each story.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2, US3)
- Include exact file paths in descriptions

## Path Conventions

- **Clean architecture service**: `src/Domain/`, `src/Application/`, `src/Infrastructure/`,
  `src/Host/`
- **Tests**: `tests/Domain.UnitTests/`, `tests/Application.UnitTests/`,
  `tests/ContractTests/`, `tests/IntegrationTests/`
- **Deployment**: `deploy/docker/`, `deploy/kubernetes/`
- Paths shown below assume the standard C# MCP service structure - adjust only when plan.md
  documents an approved exception

<!-- 
  ============================================================================
  IMPORTANT: The tasks below are SAMPLE TASKS for illustration purposes only.
  
  The /speckit.tasks command MUST replace these with actual tasks based on:
  - User stories from spec.md (with their priorities P1, P2, P3...)
  - Feature requirements from plan.md
  - Entities from data-model.md
  - Endpoints from contracts/
  
  Tasks MUST be organized by user story so each story can be:
  - Implemented independently
  - Tested independently
  - Delivered as an MVP increment
  
  DO NOT keep these sample tasks in the generated tasks.md file.
  ============================================================================
-->

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Project initialization and basic structure

- [ ] T001 Create clean architecture project structure per implementation plan
- [ ] T002 Initialize .NET solution and projects for Domain, Application, Infrastructure, and Host
- [ ] T003 [P] Configure formatting, analyzers, nullable reference types, and dependency rules
- [ ] T004 [P] Create Dockerfile and `.dockerignore` for the service host

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that MUST be complete before ANY user story can be implemented

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

Examples of foundational tasks (adjust based on your project):

- [ ] T005 Establish composition root and dependency injection boundaries in `src/Host/`
- [ ] T006 [P] Implement JWT authentication and trusted tenant context extraction in `src/Host/`
- [ ] T007 [P] Create base tenant-aware abstractions and entities in `src/Domain/` and `src/Application/`
- [ ] T008 [P] Define shared user-facing response, validation, and error conventions
- [ ] T009 [P] Configure error handling, structured logging, tracing, and health checks
- [ ] T010 [P] Setup environment and secret configuration management for Azure
- [ ] T011 Create baseline AKS deployment artifacts in `deploy/kubernetes/`
- [ ] T012 Define baseline performance budgets and validation approach for critical paths

**Checkpoint**: Foundation ready - user story implementation can now begin in parallel

---

## Phase 3: User Story 1 - [Title] (Priority: P1) 🎯 MVP

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Tests for User Story 1 ⚠️

> **NOTE: Write these tests FIRST, ensure they FAIL before implementation**

- [ ] T013 [P] [US1] Domain or application unit test in `tests/Application.UnitTests/[Name]Tests.cs`
- [ ] T014 [P] [US1] Contract test for MCP behavior in `tests/ContractTests/[Name]ContractTests.cs`
- [ ] T015 [P] [US1] Integration test for tenant-safe user journey in `tests/IntegrationTests/[Name]IntegrationTests.cs`
- [ ] T016 [P] [US1] Performance or regression validation task if story touches a critical path

### Implementation for User Story 1

- [ ] T017 [P] [US1] Create domain entities or value objects in `src/Domain/[Feature]/`
- [ ] T018 [P] [US1] Implement use case and interfaces in `src/Application/[Feature]/`
- [ ] T019 [US1] Implement infrastructure adapters in `src/Infrastructure/[Feature]/`
- [ ] T020 [US1] Expose the MCP handler or host endpoint in `src/Host/[Feature]/`
- [ ] T021 [US1] Align user-facing naming, validation, and error behavior with shared conventions
- [ ] T022 [US1] Add tenant validation, authorization, and error handling
- [ ] T023 [US1] Add logs, traces, and health or readiness behavior for user story 1 operations

**Checkpoint**: At this point, User Story 1 should be fully functional and testable independently

---

## Phase 4: User Story 2 - [Title] (Priority: P2)

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Tests for User Story 2 ⚠️

- [ ] T024 [P] [US2] Unit test in `tests/Application.UnitTests/[Name]Tests.cs`
- [ ] T025 [P] [US2] Contract test in `tests/ContractTests/[Name]ContractTests.cs`
- [ ] T026 [P] [US2] Integration test in `tests/IntegrationTests/[Name]IntegrationTests.cs`
- [ ] T027 [P] [US2] Performance or regression validation task if story touches a critical path

### Implementation for User Story 2

- [ ] T028 [P] [US2] Extend domain and application logic in `src/Domain/` and `src/Application/`
- [ ] T029 [US2] Implement infrastructure or Azure integration changes in `src/Infrastructure/`
- [ ] T030 [US2] Implement host-facing MCP changes in `src/Host/`
- [ ] T031 [US2] Align user-facing naming, validation, and error behavior with shared conventions
- [ ] T032 [US2] Integrate with User Story 1 components while preserving tenant isolation

**Checkpoint**: At this point, User Stories 1 AND 2 should both work independently

---

## Phase 5: User Story 3 - [Title] (Priority: P3)

**Goal**: [Brief description of what this story delivers]

**Independent Test**: [How to verify this story works on its own]

### Tests for User Story 3 ⚠️

- [ ] T033 [P] [US3] Unit test in `tests/Application.UnitTests/[Name]Tests.cs`
- [ ] T034 [P] [US3] Contract test in `tests/ContractTests/[Name]ContractTests.cs`
- [ ] T035 [P] [US3] Integration test in `tests/IntegrationTests/[Name]IntegrationTests.cs`
- [ ] T036 [P] [US3] Performance or regression validation task if story touches a critical path

### Implementation for User Story 3

- [ ] T037 [P] [US3] Extend domain and application logic in `src/Domain/` and `src/Application/`
- [ ] T038 [US3] Implement infrastructure or deployment changes in `src/Infrastructure/` or `deploy/`
- [ ] T039 [US3] Implement host-facing MCP changes in `src/Host/`
- [ ] T040 [US3] Align user-facing naming, validation, and error behavior with shared conventions

**Checkpoint**: All user stories should now be independently functional

---

[Add more user story phases as needed, following the same pattern]

---

## Phase N: Polish & Cross-Cutting Concerns

**Purpose**: Improvements that affect multiple user stories

- [ ] TXXX [P] Documentation updates in docs/
- [ ] TXXX Code cleanup, analyzer remediation, and refactoring
- [ ] TXXX UX consistency review across all user-facing outputs and documentation
- [ ] TXXX Performance optimization and budget validation across all stories
- [ ] TXXX [P] Additional unit, contract, and integration coverage in `tests/`
- [ ] TXXX Security hardening
- [ ] TXXX Validate Docker build and AKS deployment artifacts
- [ ] TXXX Run quickstart.md validation

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies - can start immediately
- **Foundational (Phase 2)**: Depends on Setup completion - BLOCKS all user stories
- **User Stories (Phase 3+)**: All depend on Foundational phase completion
  - User stories can then proceed in parallel (if staffed)
  - Or sequentially in priority order (P1 → P2 → P3)
- **Polish (Final Phase)**: Depends on all desired user stories being complete

### User Story Dependencies

- **User Story 1 (P1)**: Can start after Foundational (Phase 2) - No dependencies on other stories
- **User Story 2 (P2)**: Can start after Foundational (Phase 2) - May integrate with US1 but should be independently testable
- **User Story 3 (P3)**: Can start after Foundational (Phase 2) - May integrate with US1/US2 but should be independently testable

### Within Each User Story

- Tests MUST be written and FAIL before implementation
- Domain before application
- Application before infrastructure and host adapters
- Core implementation before Azure or AKS integration
- Shared UX conventions before bespoke per-story interaction changes
- Story complete before moving to next priority

### Parallel Opportunities

- All Setup tasks marked [P] can run in parallel
- All Foundational tasks marked [P] can run in parallel (within Phase 2)
- Once Foundational phase completes, all user stories can start in parallel (if team capacity allows)
- All tests for a user story marked [P] can run in parallel
- Domain and application tasks within a story marked [P] can run in parallel
- Different user stories can be worked on in parallel by different team members

---

## Parallel Example: User Story 1

```bash
# Launch all tests for User Story 1 together:
Task: "Unit test in tests/Application.UnitTests/[Name]Tests.cs"
Task: "Contract test in tests/ContractTests/[Name]ContractTests.cs"
Task: "Integration test in tests/IntegrationTests/[Name]IntegrationTests.cs"

# Launch domain and application work for User Story 1 together:
Task: "Create domain entities in src/Domain/[Feature]/"
Task: "Implement use case in src/Application/[Feature]/"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (CRITICAL - blocks all stories)
3. Complete Phase 3: User Story 1
4. **STOP and VALIDATE**: Test User Story 1 independently
5. Deploy/demo if ready

### Incremental Delivery

1. Complete Setup + Foundational → Foundation ready
2. Add User Story 1 → Test independently → Deploy/Demo (MVP!)
3. Add User Story 2 → Test independently → Deploy/Demo
4. Add User Story 3 → Test independently → Deploy/Demo
5. Each story adds value without breaking previous stories

### Parallel Team Strategy

With multiple developers:

1. Team completes Setup + Foundational together
2. Once Foundational is done:
   - Developer A: User Story 1
   - Developer B: User Story 2
   - Developer C: User Story 3
3. Stories complete and integrate independently

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Each user story should be independently completable and testable
- Verify tests fail before implementing
- Include Docker, AKS, auth, tenant isolation, observability, UX consistency, and performance tasks whenever affected
- Commit after each task or logical group
- Stop at any checkpoint to validate story independently
- Avoid: vague tasks, same file conflicts, cross-story dependencies that break independence
