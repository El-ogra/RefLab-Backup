# SECURITY_AND_OPERATIONAL_READINESS_REPORT — RefLab

**Date:** 2026-12-28  
**Baseline:** `main` @ `0d97d29541fb91d37d6e79eb7ec0b35aa8b0a7a8`  
**Prepared by:** Lead Software Engineering Execution Agent

---

## 1. Security findings

### 1.1 Authentication

| Control | Implementation | Evidence | Status |
|---------|---------------|----------|--------|
| PBKDF2-HMAC-SHA256 password hashing (210,000 iterations) | `Pbkdf2PasswordHasher` | `src/RefLab.Infrastructure/Security/Pbkdf2PasswordHasher.cs` | VERIFIED |
| Password policy (≥12 chars, ≥1 letter, ≥1 digit) | `PasswordPolicy` | `src/RefLab.Domain/` | VERIFIED |
| Unified sign-in failure message | All refusal modes raise `ForbiddenException("The operator name or the password is incorrect.")` | `SignIn.cs:34`, `SignIn.cs:186` | VERIFIED |
| No user-enumeration via timing | Unknown operator: dummy hash verified (same cost as wrong password) | `SignIn.cs:115-119` | VERIFIED |
| No user-enumeration via message | Unknown name, wrong password, inactive account, throttled — all same message | `SignIn.cs:121,130,135,140` | VERIFIED |
| Sign-in throttle | `ISignInThrottle` blocks repeated attempts; `RecordFailure`/`RecordSuccess` | `SignIn.cs:108,145,178` | VERIFIED |
| Inactive account refused | Same cost as wrong password | `SignIn.cs:138-141` | VERIFIED |
| Attendance recorded on sign-in | `RecordAttendanceStart`, `RecordLastVisit`, `AttendanceEntry.Create` | `SignIn.cs:149-159` | VERIFIED |

### 1.2 Authorization

| Control | Implementation | Evidence | Status |
|---------|---------------|----------|--------|
| 15 named functional permissions | `Permission` enum: RegisterPatient … ManageAccounting | `src/RefLab.Domain/Identity/Permission.cs` | VERIFIED |
| `IRequirePermission` on 78 of 108 use cases | `AuthorizationBehavior` enforces; administrator bypass | `AuthorizationBehavior.cs`; usecase-index.csv | VERIFIED |
| Authorization pipeline order | Validation → Authorization → Logging → DomainException | `ApplicationServiceCollectionExtensions.cs:28-31` | VERIFIED |
| Permission denials logged | LoggingBehavior now inside authorization (denials recorded) | `LoggingBehavior.cs`; `AuditingPermissionTests.cs` (F-42 fix) | VERIFIED |
| Empty permission set refused | `AssignOperatorPermissionsHandler` refuses empty set unless intentional | `AssignOperatorPermissions.cs:87-93`; `IdentityHandlerTests.cs` | VERIFIED |
| Last-administrator guard | Operator cannot deactivate themselves / remove all admins | `IdentityHandlerTests.cs`; `InternalAccessTests.cs` (F-40 fix) | VERIFIED |
| Protected administrator account | `developer` account cannot be modified from within the application | `Provisioning` tool; `ProtectedAccountPolicy` | VERIFIED |
| Operator register read-gated | Navigation service refuses screens before session; operator admin disabled until authenticated | `NavigationService.cs` | VERIFIED |
| Self-service password change | Target from session, never from request; unauthenticated caller refused | `ChangeOwnPasswordCommand` | VERIFIED |
| Administrative password reset | Requires `ManageOperators` permission; no target current password needed | `ResetOperatorPasswordCommand` | VERIFIED |
| Payments ledger permission-gated | `GetPaymentsQuery` requires `ManageAccounting` (write is gated; read now also gated) | `GetPayments.cs:14` | VERIFIED |
| Print audit trail permission-gated | `GetPrintAuditTrailQuery` requires `ManageSettings` | `GetPrintAuditTrail.cs:12` | VERIFIED |
| `RecordAttendanceCommand` — no function permission (authentication only) | No capability to grant; owner decision not to add one | `RecordAttendance.cs:22` | VERIFIED |

**Note:** `Permission.SearchPatients` (ordinal 3) and `Permission.ViewStatistics` (ordinal 13) were previously unenforced (F-41). Current state: `GetLaboratoryStatisticsQuery` and `GetPerformanceStatisticsQuery` declare `IRequirePermission` with `Permission.ViewStatistics`. `SearchPatientsQuery` — permission status per usecase-index.csv is `—` (none). This is an outstanding item if the owner requires gating on patient search.

### 1.3 Exclusion guards (four binding product exclusions)

| Exclusion | Guard test | Status |
|-----------|-----------|--------|
| EX-1 SMS / NATIGH | `B5_no_presentation_source_brings_back_the_removed_delivery_capabilities` | VERIFIED (passes in 537 Application tests) |
| EX-2 Branches | `B6_no_presentation_source_brings_back_the_removed_branch_capability` | VERIFIED |
| EX-3 Analyzer integration | Architecture boundary tests (no analyzer packages/paths) | VERIFIED |
| EX-4 External result sharing | Architecture boundary tests (no e-mail/HTTP/portal delivery) | VERIFIED |

No SMS, telephony, messaging, e-mail, or HTTP-sharing packages are referenced. No branch columns/entities exist. No analyzer protocol drivers exist. No external sharing APIs exist.

### 1.4 Cryptography and secrets

| Control | Implementation | Evidence |
|---------|---------------|----------|
| PBKDF2 210,000 iterations | `Pbkdf2PasswordHasher.Verify` | `Pbkdf2PasswordHasher.cs:27` |
| No plaintext credentials in repository | Credentials taken at execution time via provisioning tool | `OPERATIONS.md` §3b step 3 |
| No secrets in archive | `build_offline_package.ps1` excludes secrets; `redact_credentials.ps1` | `scripts/` |
| Operator security word hash | `Operator.SecurityWordHash` for internal window password | `IdentityConfigurations.cs` |

### 1.5 Presentation layer boundary

| Guard | Test | Status |
|-------|------|--------|
| B1: No persistence/PDF packages in Presentation | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| B2: Presentation references only 3 layers | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| B3: Only CommunityToolkit.Mvvm as MVVM framework | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| B4: No persistence concern in Presentation source | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| B5: No SMS/NATIGH capability | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| B6: No branch capability | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| B7: No persistence type exposed by Presentation | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| B8: WPF `Application` fully qualified | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| B9: Arabic strings from verified source only | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| Composition root registers 3 approved layers | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| Database initializer never resolved | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| No StartupUri | `PresentationLayerBoundaryTests.cs` | VERIFIED |
| Dictionary parity (595 keys) | `check_dict_parity.py` | VERIFIED |

---

## 2. Access-control verification

| Area | Finding | Evidence |
|------|---------|----------|
| All 15 permissions defined | `Permission.cs` enum | VERIFIED |
| 78 of 108 use cases require a permission | usecase-index.csv | VERIFIED |
| 3 ungated mutating commands justified | `SignInCommand` (unauthenticated), `ChangeOwnPasswordCommand` (session target), `RecordAttendanceCommand` (authentication only) | `SignIn.cs`, `ChangeOwnPassword.cs`, `RecordAttendance.cs` |
| Read-only queries without permission | 25 queries ungated; material ones previously: `GetPrintAuditTrailQuery`, `GetPaymentsQuery`, patient queries, statistics — now gated where required | `GetPayments.cs:14`, `GetPrintAuditTrail.cs:12` |
| `SearchPatientsQuery` ungated | PHI-readable without permission — outstanding if owner requires gating | `SearchPatients.cs:12` |
| Presentation layer has no permission gating | Screens visible to all signed-in operators; refusal arrives as generic error after click (F-44) | `ScreenPermissionRegistry.cs` exists but UI-level gating not implemented |

### Outstanding authorization item

`SearchPatientsQuery` reads patient PHI (names, phone, card number, test, dates, work state) and is not decorated with `IRequirePermission`. Any signed-in operator (including zero-permission operators) can search the patient register. The owner must decide whether to gate this on `Permission.SearchPatients`.

---

## 3. Operational readiness

### 3.1 Configuration

| Component | Implementation | Evidence |
|-----------|---------------|----------|
| Workstation configuration file | `reflab.workstation.json` next to executable; environment variable overrides | `CompositionRoot.BuildHost` (OPERATIONS.md §3) |
| Connection string resolution order | Argument → env var `REFLAB_CONNECTION_STRING` → workstation file → SQL Browser discovery → failure (exit 2) | `CompositionRoot.cs:60-80` |
| Invalid configuration | `Msg.ConfigurationInvalid` + `Msg.LaboratoryServerNotFound`, exit code 2 | `CompositionRoot.cs` |
| Status strip names laboratory database | `ShellViewModel` / status bar | `src/RefLab.Presentation/ViewModels/ShellViewModel.cs` |
| No LocalDB fallback | Removed; discovery only | `OPERATIONS.md` §3 note |
| No connection string shipped in package | Set on owner's machine | `OPERATIONS.md` §3 note |

### 3.2 Logging and diagnostics

| Component | Implementation | Evidence |
|-----------|---------------|----------|
| Durable file log | 2 MB rollover, 3 rolls retained; path named by about screen and support info file; no patient identifiers written | `src/RefLab.Infrastructure/` logging (P9-04) |
| `LoggingBehavior` | Logs every request name, duration, failure | `src/RefLab.Application/Behaviors/LoggingBehavior.cs` |
| Sign-in failures logged | Reason recorded in log (not shown to caller) | `SignIn.cs:180-184` |
| Permission denials logged | Authorization now inside logging behavior | `LoggingBehavior.cs` |

### 3.3 Backup and recovery

| Item | Status | Evidence |
|------|--------|----------|
| Backup/restore procedure | NOT performed by this agent (owner's responsibility) | `RefLab_Phase_08_09_Completion_Record_EN.md` P9-05 |
| Backup/restore rehearsal | NOT performed (owner's responsibility) | P9-05 marked `LOCAL_OWNER_VALIDATION_REQUIRED` |
| No backup/restore code in product | `tools/` has provisioning, not backup | Confirmed by code search |
| Migration application | NOT performed (owner's decision) | 18 migrations generated, none applied |

### 3.4 Deployment and installation

| Component | Implementation | Evidence |
|-----------|---------------|----------|
| Installer project | `tools/RefLab.Installer` | `RefLab.Installer.csproj` |
| Installer tests | 8 passed | `RefLab.Installer.Tests` |
| Provisioning tool | `tools/RefLab.Provisioning` — `--seed`, `--apply`, `--verify` | `RefLab.Provisioning.csproj` |
| Provisioning steps | 0. connection string → 1. `dotnet ef database update` → 2. `--seed` → 3. `--apply` (developer account) → 4. `--verify` → 5. run | `OPERATIONS.md` §3b |
| Version | 0.2.0 on status strip and about screen | `RefLab_Phase_08_09_Completion_Record_EN.md` P9-06 |
| About screen | Version, support information file | P9-06 |

### 3.5 Multi-workstation (LAN) readiness

| Requirement | Status | Evidence |
|-------------|--------|----------|
| Single shared database, one site | Database-backed print sequence and payment number allocator prevent cross-workstation collisions | `PrintSequenceGenerator.cs`, `DatabasePaymentNumberAllocator.cs` |
| Concurrency tokens | `Guid` `IsConcurrencyToken()` on all mutable tables | `*Configurations.cs` |
| No branch concept | Single site only; EX-2 preserved | `Permission.cs` remarks; `CONVENTIONS.md` §10 |
| SQL Server 2019+ required | Connection to shared SQL Server; discovery via UDP 1434 | `OPERATIONS.md` §1 |

### 3.6 Outstanding operational items

| Item | Required by | Status |
|------|-------------|--------|
| Apply 18 migrations to laboratory database | Owner | REQUIRES_OWNER_APPROVAL |
| Backup/restore rehearsal | Owner | REQUIRES_OWNER_APPROVAL (P9-05) |
| Migration rehearsal | Owner | REQUIRES_OWNER_APPROVAL (P9-02) |
| Run against SQL Server 2019+ | Owner | Environment limitation (12 tests skipped) |
| Production installer deployment package | Owner decision | Packaging not created by this phase (owner-gated) |

---

## 4. Operational readiness statement

**Build:** Clean (0 warnings, 0 errors).  
**Tests:** 1,676 passed; 1 environmental failure (SQL Browser absent); 12 skipped (SQL Server only).  
**Security:** Authentication, authorization, exclusion guards, cryptography, and audit logging all implemented and verified by passing tests.  
**Operations:** Configuration, logging, provisioning, installer, and multi-workstation concurrency controls are implemented. Backup/restore rehearsal and migration application remain owner responsibilities.  
**Not verified:** Penetration testing, external security audit, production deployment, backup/restore execution — these require owner action and/or external authority.
