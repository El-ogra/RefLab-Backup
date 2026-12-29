# CLINICAL_AND_DATA_INTEGRITY_REPORT — RefLab

**Date:** 2026-12-28  
**Baseline:** `main` @ `0d97d29541fb91d37d6e79eb7ec0b35aa8b0a7a8`  
**Prepared by:** Lead Software Engineering Execution Agent  
**Scope:** Clinical safety, data integrity, audit trails, historical result preservation

---

## 1. Clinical safety findings

### 1.1 No clinical values invented or modified

This agent did **not** invent, modify, or remove any clinical values, reference intervals, diagnostic rules, or medical interpretations. All clinical content is sourced from:
- The embedded clinical catalogue (`clinical-catalogue.json`): 503 tests, 1,152 reference ranges, 48 sub-groups, 70 units, 167 conversion factors
- Clinical constants stored as data in the database (resolved by `ClinicalConstantResolver` at runtime — never hard-coded)
- Haematocrit and coagulation profile configuration maintained through the catalogue administration screen (requires clinical approval per DEC-21.7)

### 1.2 Reference intervals and provenance

| Safeguard | Implementation | Evidence |
|-----------|---------------|----------|
| Age- and sex-dependent reference intervals | `ReferenceRangeSelector` ranks by sex specificity then band width; raises `AmbiguousReferenceRangeException` rather than choosing arbitrarily | `src/RefLab.Domain/Rules/ReferenceRangeSelector.cs`; `CatalogueHandlerTests.cs` |
| Age unit matching — band matches only in patient's own unit | `AgeBand.Contains` refuses to match when the patient's age unit differs from the band's unit | `src/RefLab.Domain/ValueObjects/AgeBand.cs` |
| Unrecorded age receives no age-scoped band (no infant band for unknown age) | Age passed exactly as recorded; no age-conversion rule invented | `src/RefLab.Application/Features/Patients/PatientAgeResolver.cs`; `OrderTests.cs:116-118` |
| Physiological-condition-qualified ranges | `ReferenceRangeSelector.Select` accepts `ConditionCode`; condition-qualified range applies only to patients carrying that condition | `src/RefLab.Domain/Rules/ReferenceRangeSelector.cs`; `CreateReferenceRangeCommand` |
| Range frozen at ordering time | `ReferenceSnapshot.Capture` freezes range, critical interval, and classification onto the order test | `src/RefLab.Domain/Patients/ReferenceSnapshot.cs`; `OrderTests.cs:151` |
| Released results not reclassified against refreshed ranges | `GetReferenceRangeForPatientQuery` with `OverrideReleasedResult` guard | `ReferenceRangeRefreshTests.cs` |

### 1.3 Result entry, validation, authorization, release

| Safeguard | Implementation | Evidence |
|-----------|---------------|----------|
| Result value validation (empty rejected) | `EnterResultCommand` validator | `ResultHandlerTests.cs` — "An empty result value is rejected by validation" |
| Unknown test rejected | `OrderTestsHandler` validates test codes against catalogue | `ResultHandlerTests.cs` — "An unknown requested test is rejected" |
| Result classification against frozen range | `ResultClassificationPolicy.ClassifyQualitative` maps through `TestOutcome` vocabulary | `src/RefLab.Domain/Rules/ResultClassificationPolicy.cs` |
| Review required before print | Unreviewed results cannot be printed | `ResultHandlerTests.cs` — "An unreviewed result cannot be printed" |
| Hand-over requires settlement | `HandOverResultsHandler` refuses unsettled accounts | `ResultHandlerTests.cs` — "An account that is not settled cannot be handed over" |
| Payment cannot exceed balance | `RecordPaymentHandler` rejects over-payment | `PaymentSettlementTests.cs` — "A payment that exceeds the balance is refused" |
| Negative payment rejected | Validator guard | `PaymentSettlementTests.cs` — "A negative payment is refused by the validator" |

### 1.4 Result amendment and correction history

| Safeguard | Implementation | Evidence |
|-----------|---------------|----------|
| Amendment history recorded | `OrderTest.RecordAmendment` used by review and print paths | `src/RefLab.Domain/Patients/OrderTest.cs:490` |
| Release guards on mutators | 8 `OrderTest` mutators protected after review/print/handover including `AttachReferenceSnapshot` | `OrderTestReleaseGuardTests.cs` (F-47) |
| Audit attribution on changes | `SetPrice`, `AttachReferenceSnapshot` etc. record operator name and ID | `OrderTest.cs` mutators |

### 1.5 Historical result preservation

- Reference snapshots are immutable once frozen; no operation silently deletes, overwrites, or conceals previously released clinical results or their audit history.
- `PatientHistory` entity captures previous results for repeated tests (longitudinal clinical function).
- `PrintAudit` records every issued document with operator, timestamp, and sequence number.

### 1.6 Critical-result handling

| Safeguard | Implementation | Evidence |
|-----------|---------------|----------|
| Critical interval in reference snapshot | `ReferenceSnapshot` captures `CriticalInterval` alongside range | `src/RefLab.Domain/Patients/ReferenceSnapshot.cs` |
| Result classification includes `Critical` | `ResultClassification` enum: Normal, Abnormal, Critical, Invalid, NeedsReview | `src/RefLab.Domain/Enums/ResultClassification.cs` |
| Critical results counted against frozen range | `ResultClassificationPolicy` classifies against `ReferenceSnapshot`, not current catalogue | `ReferenceRangeRefreshTests.cs` |

---

## 2. Data integrity verification

### 2.1 Concurrency control

| Safeguard | Implementation | Evidence |
|-----------|---------------|----------|
| Optimistic concurrency tokens | `Guid` `IsConcurrencyToken()` on all mutable tables (Patients, PatientOrders, OrderTests, Payments, ReferringParties, PriceLists, TestDefinitions, ReferenceRanges, LaboratorySettings, Operators, AttendanceEntries, PrintAudits, ClinicalConstants, PhysiologicalConditions, TestGroups, Abbreviations, Units, CorrectionFactors) | `*Configurations.cs` — `builder.Property<Guid>("ConcurrencyToken").IsConcurrencyToken()`; migration `20261227075951_AddConcurrencyTokensToMutableTables` |
| Concurrency exception mapped to operator message | `ConcurrencyException` → operator-facing message | `src/RefLab.Application/Common/ConcurrencyException.cs` |

### 2.2 Unique constraints and identifiers

| Constraint | Implementation | Evidence |
|------------|---------------|----------|
| 13-character order identifier | `IdentifierAllocator.Allocate` builds 2/2/5/3 segments + trailing char; `InvalidOrderIdentifierException` on wrong length | `src/RefLab.Domain/Rules/IdentifierAllocator.cs`; `OrderIdentifierRoundTripTests.cs` |
| Unique index on payments number | Migration `20261210125603_AddUniqueIndexOnPaymentsNumber` | `Persistence/Migrations/` |
| Unique index on price list logical key | Migration `20261210125639_AddUniqueIndexOnPriceListsLogicalKey` | `Persistence/Migrations/` |
| Unique index on patient order legacy identifier | Migration `20261210125644_AddUniqueIndexOnPatientOrdersLegacyIdentifier` | `Persistence/Migrations/` |
| Unique index on patient order barcode | Migration `20261210125649_AddUniqueIndexOnPatientOrdersBarcode` | `Persistence/Migrations/` |
| Atomic report sequence allocation | `DatabaseSequenceAllocator` reserves atomically in DB; origin from `LaboratorySettings.ReportSequenceStart` | `src/RefLab.Infrastructure/Reports/PrintSequenceGenerator.cs` |
| Atomic payment number allocation | `DatabasePaymentNumberAllocator` reserves atomically in DB | `src/RefLab.Infrastructure/Billing/DatabasePaymentNumberAllocator.cs` |

### 2.3 Money integrity

| Safeguard | Implementation | Evidence |
|-----------|---------------|----------|
| `decimal` (18,4) for money — never `double` | `Money` and `Percentage` value objects use `decimal` | `src/RefLab.Domain/ValueObjects/Money.cs`, `Percentage.cs` (CONVENTIONS §11) |
| Currency from laboratory settings | `LaboratorySettings.DefaultCurrencyCode` governs orders, stock take, reports | `LaboratoryCurrencyTests.cs` |
| No silent rounding of money | `decimal(18,4)` with explicit `HasPrecision` | `BillingConfigurations.cs` |
| Discount bounded by operator ceiling | `SetOrderDiscountHandler` refuses discount above operator ceiling | `CommercialChainTests.cs` |

### 2.4 Transaction consistency

| Safeguard | Implementation | Evidence |
|-----------|---------------|----------|
| Single `SaveChangesAsync` per handler via `IUnitOfWork` | `IUnitOfWork.SaveChangesAsync` — the only save operation | `src/RefLab.Application/Abstractions/IUnitOfWork.cs` |
| Validation → Authorization → Logging → DomainException pipeline | Four MediatR behaviours in ordered sequence | `src/RefLab.Application/Behaviors/`; `ARCHITECTURE.md` §2 |

---

## 3. Audit-trail verification

| Audit element | Implementation | Evidence |
|---------------|---------------|----------|
| Sign-in success/failure logged | `SignInHandler.Refuse` logs reason; `RecordSuccess` clears throttle | `SignIn.cs:175-186` |
| Sign-in failure reason recorded (not shown to caller) | Unified failure message; reason in log only | `SignInCommand.FailureMessage`; `Refuse` method |
| Print audit row per document | All 10 document generators write `PrintAudit` rows | `PrintAuditTests.cs` (integration) |
| Payment operator attribution | `Payment` records operator who took it | `RecordPayment.cs`; `PaymentSettlementTests.cs` |
| Hand-over payment operator attribution | `HandOverResultsHandler` records operator | `HandOverResults.cs:74-84` |
| Attendance events recorded | `RecordAttendanceCommand` creates `AttendanceEntry` for all 4 event types | `RecordAttendance.cs`; `AuditingHandlerTests.cs` |
| Operator last visit recorded | `SignInHandler` calls `RecordLastVisit` | `SignIn.cs:150` |
| No credentials in audit logs | Password never recorded; only refusal reason | `SignIn.cs` remarks |

---

## 4. Outstanding clinical approvals

| Item | Description | Required authority | Status |
|------|-------------|-------------------|--------|
| Haematocrit derivation factor | CBCCONS factor; derivation unavailable pending approval (DEC-21.7 = OPT-C) | Clinical authority | REQUIRES_EXTERNAL_AUTHORITY_APPROVAL |
| International Sensitivity Index (ISI) | PTCONS factor; derivation unavailable pending approval | Clinical authority | REQUIRES_EXTERNAL_AUTHORITY_APPROVAL |
| Reference interval provenance | Catalogue ranges carry laboratory's own values; no LOINC/UCUM mapping (terminology is the laboratory's) | Laboratory | REQUIRES_OWNER_CONFIRMATION |
| Westgard rule | Registered as defined, not implemented | Clinical authority | REQUIRES_EXTERNAL_AUTHORITY_APPROVAL |
| Age-normalisation rule | No conversion between days/months/years (requires approved boundaries) | Clinical authority | REQUIRES_EXTERNAL_AUTHORITY_APPROVAL |

---

## 5. Data integrity statement

**No operation silently deletes, overwrites, or conceals previously released clinical results or their audit history.** All 18 migrations are additive (none modify or drop existing tables/columns). All mutations pass through `IUnitOfWork` with a single `SaveChangesAsync` per handler. Concurrency tokens prevent silent last-write-wins. Reference snapshots freeze ranges at ordering time so later catalogue edits cannot rewrite issued results.

**Residual risk:** 12 SQL Server-only tests could not be executed (no SQL Server instance). These include schema validation (money scale, date/time offset, collation, migration idempotency) and sequence allocation tests. These must be re-run by the owner against SQL Server 2019+ before production deployment.
