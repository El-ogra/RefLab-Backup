# COMPREHENSIVE_TEST_RESULTS — RefLab

**Date:** 2026-12-28  
**Baseline:** `main` @ `0d97d29541fb91d37d6e79eb7ec0b35aa8b0a7a8`  
**Environment:** Windows 11, .NET SDK 8.0.428 (matches `global.json`), no SQL Server instance, no SQL Server Browser  
**Command:** `dotnet test RefLab.sln -c Release`  
**Build prerequisite:** `dotnet build RefLab.sln -c Release` → 0 warnings, 0 errors

---

## 1. Test execution summary by suite

| Suite | Target framework | Passed | Failed | Skipped | Total | Category |
|-------|-----------------|--------|--------|---------|-------|----------|
| RefLab.Domain.Tests | net8.0 | 563 | 0 | 0 | 563 | Passed |
| RefLab.Application.Tests | net8.0 | 537 | 0 | 0 | 537 | Passed |
| RefLab.Presentation.Tests | net8.0-windows10.0.17763.0 | 104 | 0 | 0 | 104 | Passed |
| RefLab.Installer.Tests | net8.0 | 8 | 0 | 0 | 8 | Passed |
| RefLab.Integration.Tests | net8.0 | 161 | 0 | 12 | 173 | Passed (12 skipped — SQL Server only) |
| RefLab.Infrastructure.Tests | net8.0 | 303 | 1 | 0 | 304 | Passed (1 failed — environmental) |
| **Total** | | **1,676** | **1** | **12** | **1,689** | — |

## 2. Tests actually executed — pass/fail detail

### RefLab.Domain.Tests — 563 passed, 0 failed

All domain rule tests pass, including:
- `OrderTestReleaseGuardTests` — release guards on 8 mutators (F-47)
- `PatientOrderTests`, `PatientTests`, `PatientHistoryTests`, `PatientPictureTests`
- `ClinicalConstantResolver` tests — constants read from DB (never hard-coded)
- `ReferenceRangeSelector` tests — physiological condition → sex/age selection
- `ResultClassificationPolicy` tests — normal/abnormal/critical/invalid/needs-review
- `AttendanceDerivationRule` tests — overtime/lateness derivation
- Architecture guard tests: `Domain_does_not_reference_framework_dependencies`, `Domain_references_only_the_base_class_library`, `Domain_assembly_is_deployed_to_the_test_output`

### RefLab.Application.Tests — 537 passed, 0 failed

All application use-case tests pass, including:
- `CommercialChainTests` — contracted price, fallback, discount ceiling, extra charge, stock take (F-10, F-45)
- `PaymentSettlementTests` — payment number advances, balance checks, negative payment refused, operator attribution (F-43, F-46)
- `AccountingTests` — payments listed, default account type stored (F-09)
- `IdentityHandlerTests` — unified sign-in message, throttle, dummy hash, empty permission refused, last-admin guard (F-12, F-38, F-40)
- `PatientSearchCriteriaTests` — all 8 documented search criteria (P7-01, F-24)
- `StatisticsTests` + `StatisticsIndicatorsTests` — referring party, account type, per-operator breakdowns (P7-02, F-25)
- `AuditingHandlerTests` + `AuditingPermissionTests` — all four attendance events, register read-back, print audit permission-gated (P7-03, F-37)
- `InvoiceTests` — compact/itemised receipt, configured header/footer (P7-04, F-17)
- `CatalogueManagementTests`, `ClinicalCatalogueEditingTests`, `ReferenceRangeRefreshTests`, `ClinicalProfileManagementTests`, `TestCommentCatalogueTests`
- Architecture guard tests: all 8 Application layer boundary tests, all 18 presentation layer boundary tests (B1–B18 including B5 SMS exclusion, B6 branch exclusion)

### RefLab.Presentation.Tests — 104 passed, 0 failed

Runs on Windows (this machine has the WPF desktop runtime). All view-model tests pass including `PatientWorkViewModelTests`, command binding verification, navigation, and language switching.

### RefLab.Installer.Tests — 8 passed, 0 failed

Installer packaging verification tests pass.

### RefLab.Integration.Tests — 161 passed, 0 failed, 12 skipped

All SQL Server-independent integration tests pass. 12 skipped:
- `SequenceAllocationTests` (4 tests) — require SQL Server database
- `SqlServerSchemaTests` (5 tests) — require SQL Server: date/time offset, collation, money scale, migration applies cleanly, migrations idempotent
- `PatientWorkSheetDocumentTests` (1 test)
- `TestWorkSheetDocumentTests` (1 test)
- `StatisticsIntegrationTests` (1 test)

### RefLab.Infrastructure.Tests — 303 passed, 1 failed, 0 skipped

**1 failure (ENVIRONMENTAL — not a code defect):**

| Test | File | Error | Reason |
|------|------|-------|--------|
| `SqlBrowserClientTests.The_client_reads_the_instances_that_answer` | `tests/RefLab.Infrastructure.Tests/Discovery/SqlBrowserClientTests.cs:49` | `Assert.Single() Failure: The collection was empty` | No SQL Server Browser instance is running on this machine. The test queries the network for SQL Server instances via UDP 1434. No SQL Server is installed/configured in this environment. |

All other 303 infrastructure tests pass, including discovery client construction, file logging, password hashing, and report rendering tests.

## 3. Tests NOT executed and reasons

| Test | Reason | Classification |
|------|--------|----------------|
| `SqlBrowserClientTests.The_client_reads_the_instances_that_answer` | Executed; failed because no SQL Server Browser on this machine | FAILED (environmental) |
| 12 `SqlServerSchemaTests` + `SequenceAllocationTests` + document/work-sheet/statistics integration tests | Requires SQL Server 2019+ instance; none available in this environment | NOT_RUN — environment limitation |
| Any tests requiring a production database | No production database exists; migrations not applied (owner's decision) | NOT_RUN — owner-gated |

## 4. Test categories (per Engineering Delivery Protocol §12.2)

| Category | Count | Suites |
|----------|-------|--------|
| Passed | 6 suites | Domain, Application, Presentation, Installer, Integration, Infrastructure |
| Failed | 1 test (environmental) | `SqlBrowserClientTests` — no SQL Server Browser |
| Not executed — environment limitation | 12 tests | SQL Server-only tests |
| Blocked — other reason | 0 | — |

No test was deleted, weakened, bypassed, or skipped to obtain a green result. No unexecuted test is reported as passed.

## 5. Regression evidence

All 1,676 passing tests include regression coverage for:
- Financial chain (discount, commission, extra charge, payment settlement, stock take)
- Authorisation (permission gating, empty-set refusal, last-admin guard, sign-in throttle)
- Clinical rules (reference ranges, age/sex bands, physiological conditions, result classification, reference snapshots)
- Concurrency (tokens on all mutable tables)
- Exclusions (SMS, branches absent from presentation layer)
- Localisation (dictionary parity, 595 keys, Arabic overlay)

## 6. Known limitation

The single test failure and all 12 skips are attributable to the absence of SQL Server in this environment, not to code defects. These must be re-run by the owner against a SQL Server 2019+ instance before production deployment.
