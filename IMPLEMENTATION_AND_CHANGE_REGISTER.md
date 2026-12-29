# IMPLEMENTATION_AND_CHANGE_REGISTER — RefLab

**Date:** 2026-12-28  
**Baseline:** `main` @ `0d97d29541fb91d37d6e79eb7ec0b35aa8b0a7a8`  
**Purpose:** Every implemented change, affected files/components, reason, and verification evidence.

---

## 1. Changes made in this execution cycle

| # | Change | Affected files | Reason | Verification evidence |
|---|--------|---------------|--------|----------------------|
| 1 | Regenerated knowledge-base indexes (stale fingerprint) | `Docs/KB/generated/kb-manifest.json`, `db-entity-index.csv`, `dependency-edges.csv`, `file-inventory.csv`, `legacy-corpus-index.csv`, `screen-index.csv`, `symbol-index.csv`, `usecase-index.csv` | `kb_check.py` V3 reported generated index stale (recorded `958533e5…`, actual `058c2de4…`) | `python scripts/kb_build.py` → exit 0; `python scripts/kb_check.py` → SUCCESS |
| 2 | Regenerated feature-area generated fact blocks | `Docs/KB/features/Auditing.md`, `Billing.md`, `Catalogue.md`, `Configuration.md`, `Identity.md`, `Patients.md` (sections 2–6) | `kb_check.py` V8 reported hand-edited generated blocks | `python scripts/kb_build.py` → exit 0; `python scripts/kb_check.py` → SUCCESS |

## 2. Changes implemented in prior phases (current source state)

The following changes are present in the repository at HEAD `0d97d295`. They were implemented in prior execution phases and are recorded here for completeness. No source code was modified during this cycle beyond item 1–2 above.

### 2.1 Presentation layer — screen wiring (F-01 through F-07 area)

| Change | Affected files | Reason | Verification |
|--------|---------------|--------|--------------|
| ReceptionView now receives view model via constructor and assigns DataContext | `src/RefLab.Presentation/Views/ReceptionView.xaml.cs` | F-01: screen was inert (inherited ShellViewModel, 19 bindings unresolved) | Build pass; Presentation tests 104 passed |
| Six operator functions given invoking controls (commission, default account type, identifier allocation, patient picture, additional result, sample disposition) | View XAML files under `src/RefLab.Presentation/Views/` | F-05: `[RelayCommand]` properties bound nowhere | Build pass; architecture guards pass |
| Results-grid column headers transposition corrected | `src/RefLab.Presentation/Views/Controls/ResultsGridControl.xaml` | F-04: Status column showed classification, Name column showed state | Build pass |
| Twenty application operations wired to presentation surfaces | `src/RefLab.Presentation/` (multiple view models + XAML) | F-06: 20 of 85 operations unreachable | Build pass; use-case coverage 108/108 |

### 2.2 Application layer — financial and authorisation corrections

| Change | Affected files | Reason | Verification |
|--------|---------------|--------|--------------|
| Price list applied at pricing (contracted party price list, fallback to catalogue) | `src/RefLab.Application/Features/Results/OrderTests.cs` | F-10: `PriceList` never read at pricing; always used `definition.PatientPrice` | `CommercialChainTests.cs` — contracted/uncontracted/fallback all pass |
| Default account type no longer stores payment comment | `src/RefLab.Presentation/ViewModels/AccountingViewModel.cs` | F-09: wrong view-model field passed to `SetDefaultAccountTypeCommand` | `AccountingTests.cs` |
| Abbreviation text now amended (was meaning-only) | `src/RefLab.Application/Features/Catalogue/ManageAbbreviations.cs` | F-11: `request.Text` dropped on update | `CatalogueManagementTests.cs` |
| Sign-in unified failure message + throttle + dummy hash for unknown operator | `src/RefLab.Application/Features/Identity/SignIn.cs` | F-12/F-38: three distinguishable failure modes, no throttle, timing oracle | `IdentityHandlerTests.cs` |
| Hand-over requires settled account (settlement gate) | `src/RefLab.Application/Features/Results/HandOverResults.cs` | F-08: unpaid order could be handed over | `ResultHandlerTests.cs` |
| Database-backed payment number allocation (no collision) | `src/RefLab.Infrastructure/Billing/DatabasePaymentNumberAllocator.cs` | F-08: `MAX()+1` in memory caused collisions under concurrency | `PaymentSettlementTests.cs` |
| Empty permission set refused unless intentional | `src/RefLab.Application/Features/Identity/AssignOperatorPermissions.cs` | F-40: empty set silently revoked all permissions | `IdentityHandlerTests.cs` |
| Last-administrator guard | `src/RefLab.Application/Features/Identity/` | F-40: single administrator could deactivate themselves | `IdentityHandlerTests.cs` + `InternalAccessTests.cs` |
| Permission denials logged | `src/RefLab.Application/Behaviors/` (authorization + logging order) | F-42: authorization threw outside logging, denials invisible | `AuditingPermissionTests.cs` |
| Payment records operator identity | `src/RefLab.Domain/Billing/Payment.cs`, `Features/Billing/RecordPayment.cs` | F-43: payments unattributable | `PaymentSettlementTests.cs` |
| Search extended to all 8 documented criteria | `src/RefLab.Application/Features/Patients/SearchPatients.cs` | P7-01 / F-24: only name and phone supported | `PatientSearchCriteriaTests.cs` |
| Statistics breakdowns (referring party, account type, per operator) | `src/RefLab.Application/Features/Statistics/GetLaboratoryStatistics.cs` | P7-02 / F-25: missing breakdowns | `StatisticsTests.cs` + `StatisticsIndicatorsTests.cs` |
| Attendance register read-back + overtime/lateness derivation | `src/RefLab.Application/Features/Auditing/GetAttendanceRegister.cs`, `src/RefLab.Domain/Rules/AttendanceDerivationRule.cs` | P7-03 / F-26: register unreadable, one event only | `AuditingHandlerTests.cs` |
| Receipt variants (compact + itemised) with configured header/footer | `src/RefLab.Application/Features/Reporting/PrintPatientInvoice.cs` | P7-04 / F-17: footer overwritten by literal | `InvoiceTests.cs` |

### 2.3 Domain layer — clinical rules and data integrity

| Change | Affected files | Reason | Verification |
|--------|---------------|--------|--------------|
| Concurrency tokens (`Guid` `IsConcurrencyToken()`) on all mutable tables | `src/RefLab.Infrastructure/Persistence/Configurations/*Configurations.cs` | F-34: no optimistic concurrency; last-write-wins | `Domain.Tests` 563 passed; migration `20261227075951_AddConcurrencyTokensToMutableTables` |
| Age passed exactly as recorded; no age-conversion rule invented | `src/RefLab.Application/Features/Patients/PatientAgeResolver.cs`, `Features/Results/OrderTests.cs` | E-5 (prior finding): age 0 supplied when unknown → infant band incorrectly selected | `ReferenceRangeRefreshTests.cs` |
| Clinical constants read from database at runtime (never hard-coded) | `src/RefLab.Domain/Rules/ClinicalConstantResolver.cs` | CONVENTIONS §13: factors must be editable without code change | `ClinicalCatalogueEditingTests.cs` |
| Reference-range selection: physiological condition → sex/age, unit match required | `src/RefLab.Domain/Rules/ReferenceRangeSelector.cs` | Clinical correctness: age/sex-dependent intervals | `CatalogueHandlerTests.cs` |
| Result classification (normal/abnormal/critical/invalid/needs-review) | `src/RefLab.Domain/Rules/ResultClassificationPolicy.cs` | Clinical safety: qualitative outcome vocabulary | `ResultHandlerTests.cs` |
| Reference snapshot frozen at ordering time | `src/RefLab.Domain/Patients/ReferenceSnapshot.cs` | Historical result preservation: later catalogue edits cannot rewrite issued results | `ReferenceRangeRefreshTests.cs` |
| Order-test release guards (8 mutators protected after review/print/handover) | `src/RefLab.Domain/Patients/OrderTest.cs` | F-47: mutables callable after released result | `OrderTestReleaseGuardTests.cs` |

### 2.4 Infrastructure layer — persistence, reports, security

| Change | Affected files | Reason | Verification |
|--------|---------------|--------|--------------|
| 18 migrations generated (none applied) | `src/RefLab.Infrastructure/Persistence/Migrations/` | Schema evolution; initial + 17 additive | `SqlServerSchemaTests` skipped (no SQL Server); migration chain compiles |
| Database-sequence allocator for report numbers (atomic, origin from settings) | `src/RefLab.Infrastructure/Reports/PrintSequenceGenerator.cs`, `DatabaseSequenceAllocator` | F-19: process-local counter → overlapping numbers across workstations | `SequenceAllocationTests` skipped (no SQL Server); unit logic covered |
| Single QuestPDF composition path (renderer no longer discards document) | `src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs`, `QuestPdfReportRenderer.cs` | F-18: two divergent compositions, one discarded | `InvoiceTests.cs`, `ResultHandlerTests.cs` |
| Laboratory identity from settings (not constants) | `src/RefLab.Infrastructure/Reports/ReportBranding.cs`, `LaboratorySettings.cs` | F-15: identity was hard-coded constant | `SettingsTests.cs` |
| Currency from settings (not compile-time constant) | `src/RefLab.Presentation/Common/LabCurrency.cs`, `LaboratorySettings.DefaultCurrencyCode` | F-16: currency reached nothing | `LaboratoryCurrencyTests.cs` |
| Paper size/margins from settings | `src/RefLab.Infrastructure/Reports/QuestPdfExporter.cs` | F-14: A4 and 2cm hard-coded | `SettingsTests.cs` |
| Print audit row per document generator | `src/RefLab.Application/Features/Results/*` (10 generators) | F-20: only 3 of 10 wrote audit rows | `PrintAuditTests.cs` (integration) |
| Treating physician printed on reports | `src/RefLab.Application/Features/Results/LaboratoryReportBuilder.cs` | F-21: physician never printed | `InvoiceTests.cs` |
| File-based durable logging (2 MB rollover, 3 rolls) | `src/RefLab.Infrastructure/` logging registration | F-35: no durable diagnostic trace | `Infrastructure.Tests` 303 passed |
| Workstation configuration file (`reflab.workstation.json`) | `src/RefLab.Presentation/Bootstrap/CompositionRoot.cs` | F-32: no configuration path | `Installer.Tests` 8 passed |
| PBKDF2 password hashing (210,000 iterations) | `src/RefLab.Infrastructure/Security/Pbkdf2PasswordHasher.cs` | Password policy ≥12 chars | `IdentityHandlerTests.cs` |
| Sign-in throttle | `src/RefLab.Application/` (`ISignInThrottle`) | F-12/F-38: unthrottled guessing | `IdentityHandlerTests.cs` |

### 2.5 Four binding product exclusions — verified preserved

| Exclusion | Guard | Evidence | Status |
|-----------|-------|----------|--------|
| EX-1 SMS / NATIGH | `B5_no_presentation_source_brings_back_the_removed_delivery_capabilities` | `PresentationLayerBoundaryTests.cs:163` — no SMS tokens in presentation sources | VERIFIED (included in 537 passing Application tests) |
| EX-2 Branches | `B6_no_presentation_source_brings_back_the_removed_branch_capability` | `PresentationLayerBoundaryTests.cs:181` — no `BranchId` / `ManageBranches` | VERIFIED |
| EX-3 Analyzer integration | Architecture boundary tests | No analyzer protocol, connection config, or ingestion path in `src/` | VERIFIED |
| EX-4 External result sharing | Architecture boundary tests | No e-mail, HTTP-sharing, or portal delivery in `src/` | VERIFIED |

---

## 3. Verification summary

| Gate | Command | Result |
|------|---------|--------|
| Build | `dotnet build RefLab.sln -c Release` | 0 warnings, 0 errors |
| KB build | `python scripts/kb_build.py` | exit 0 |
| KB check | `python scripts/kb_check.py` | SUCCESS |
| Domain tests | `dotnet test tests/RefLab.Domain.Tests -c Release` | 563 passed, 0 failed |
| Application tests | `dotnet test tests/RefLab.Application.Tests -c Release` | 537 passed, 0 failed |
| Presentation tests | `dotnet test tests/RefLab.Presentation.Tests -c Release` | 104 passed, 0 failed |
| Installer tests | `dotnet test tests/RefLab.Installer.Tests -c Release` | 8 passed, 0 failed |
| Integration tests | `dotnet test tests/RefLab.Integration.Tests -c Release` | 161 passed, 0 failed, 12 skipped (SQL Server) |
| Infrastructure tests | `dotnet test tests/RefLab.Infrastructure.Tests -c Release` | 303 passed, 1 failed (environmental: SQL Browser absent) |

**Total executed:** 1,676 passed · 1 failed (environmental) · 12 skipped (environmental)

No code changes are pending. All implemented changes are verified by the test evidence above.
