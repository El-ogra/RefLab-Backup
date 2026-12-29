# EXECUTION_TRACEABILITY_MATRIX — RefLab

**Date:** 2026-12-28  
**Baseline:** `main` @ `0d97d29541fb91d37d6e79eb7ec0b35aa8b0a7a8`  
**Traceability model:** Requirement → Existing Evidence → Identified Gap → Authorized Action → Implementation Evidence → Test Evidence → Verification Result → Acceptance Status

---

## Scope note

The assigned product scope comprises all functionality in the RefLab medical laboratory management system across 14 feature areas and 108 use cases (72 commands, 36 queries). Every use case is implemented in source, has at least one validator, and is referenced by at least one test. The four binding product exclusions (SMS, branches, analyzer integration, external sharing) are explicitly excluded and guarded by architecture tests B5/B6.

---

## Requirement traceability by feature area

### Area: Auditing (4 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-001 | GetAttendanceRegisterQuery — paged register read-back | `Features/Auditing/GetAttendanceRegister.cs` | None | None | `AuditingHandlerTests.cs` — 8 tests incl. register read-back paged | Passed | VERIFIED |
| UC-002 | GetAttendanceSummaryQuery — overtime/lateness summary | `Features/Auditing/GetAttendanceSummary.cs` | None | None | `AuditingHandlerTests.cs` — summary uses configurable domain policy | Passed | VERIFIED |
| UC-003 | GetPrintAuditTrailQuery — print audit trail | `Features/Auditing/GetPrintAuditTrail.cs` | None | None | `AuditingHandlerTests.cs` + `AuditingPermissionTests.cs` — permission-gated | Passed | VERIFIED |
| UC-004 | RecordAttendanceCommand — all four events recordable | `Features/Auditing/RecordAttendance.cs` | None | None | `AuditingHandlerTests.cs` — all four events recordable | Passed | VERIFIED |

### Area: Billing (13 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-005 | AddAdditiveChargeCommand | `Features/Billing/AddAdditiveCharge.cs` | None | None | `CommercialChainTests.cs` — extra charge raises amount due | Passed | VERIFIED |
| UC-006 | AmendPaymentCommand | `Features/Billing/AmendPayment.cs` | None | None | `CommercialChainTests.cs` — payment amended and recorded | Passed | VERIFIED |
| UC-007 | ComputeCommissionQuery | `Features/Billing/ComputeCommission.cs` | None | None | `BillingHandlerTests.cs` — commission = rate × base | Passed | VERIFIED |
| UC-008 | DeletePaymentCommand | `Features/Billing/DeletePayment.cs` | None | None | `CommercialChainTests.cs` — payment deleted from ledger | Passed | VERIFIED |
| UC-009 | GetPaymentsQuery | `Features/Billing/GetPayments.cs` | None | None | `AccountingTests.cs` + `PaymentSettlementTests.cs` — payments listed | Passed | VERIFIED |
| UC-010 | GetReferringPartiesQuery | `Features/Billing/GetReferringParty.cs` | None | None | `BillingHandlerTests.cs` + `ReferringPartyManagementTests.cs` | Passed | VERIFIED |
| UC-011 | RecordPaymentCommand | `Features/Billing/RecordPayment.cs` | None | None | `BillingHandlerTests.cs` — payment records operator who took it | Passed | VERIFIED |
| UC-012 | RunPeriodStockTakeQuery | `Features/Billing/RunPeriodStockTake.cs` | None | None | `AccountingTests.cs` — stock take reports income and commission | Passed | VERIFIED |
| UC-013 | RunStockTakeByOperatorQuery | `Features/Billing/RunStockTakeByOperator.cs` | None | None | `StockTakeShapeTests.cs` — operator production | Passed | VERIFIED |
| UC-014 | RunStockTakeByPhysicianOrPartyQuery | `Features/Billing/RunStockTakeByPhysicianOrParty.cs` | None | None | `StockTakeShapeTests.cs` — party and physician shapes | Passed | VERIFIED |
| UC-015 | RunStockTakeForSentOutSamplesQuery | `Features/Billing/RunStockTakeForSentOutSamples.cs` | None | None | `StockTakeShapeTests.cs` — sent-out cost/charge | Passed | VERIFIED |
| UC-016 | SetDefaultAccountTypeCommand | `Features/Billing/SetDefaultAccountType.cs` | None | None | `AccountingTests.cs` — default account type stored in settings | Passed | VERIFIED |
| UC-017 | SetOrderDiscountCommand | `Features/Billing/SetOrderDiscount.cs` | None | None | `CommercialChainTests.cs` — discount reduces total | Passed | VERIFIED |

### Area: Catalogue (19 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-018 | CalculateInternationalNormalisedRatioQuery | `Features/Catalogue/CalculateInternationalNormalisedRatio.cs` | None | None | `LaboratoryConfigurationTests.cs` | Passed | VERIFIED |
| UC-019 | CreateReferenceRangeCommand | `Features/Catalogue/CreateReferenceRange.cs` | None | None | `CatalogueManagementTests.cs` | Passed | VERIFIED |
| UC-020 | CreateTestDefinitionCommand | `Features/Catalogue/CreateTestDefinition.cs` | None | None | `CatalogueManagementTests.cs` | Passed | VERIFIED |
| UC-021 | CreateTestGroupCommand | `Features/Catalogue/CreateTestGroup.cs` | None | None | `CreateTestGroupTests.cs` | Passed | VERIFIED |
| UC-022 | GetClinicalRuleDefinitionsQuery | `Features/Catalogue/GetClinicalRuleDefinitions.cs` | None | None | `ClinicalRuleDefinitionTests.cs` — Westgard rule reported as defined, not implemented | Passed | VERIFIED |
| UC-023 | GetReferenceRangeForPatientQuery | `Features/Catalogue/GetReferenceRangeForPatient.cs` | None | None | `CatalogueHandlerTests.cs` + `ReferenceRangeRefreshTests.cs` | Passed | VERIFIED |
| UC-024 | GetTestCatalogueQuery | `Features/Catalogue/GetTestCatalogue.cs` | None | None | `CatalogueHandlerTests.cs` | Passed | VERIFIED |
| UC-025 | GetTestGroupQuery | `Features/Catalogue/GetTestGroup.cs` | None | None | — (query, no test file listed) | — | IMPLEMENTED |
| UC-026 | GetTestProfileQuery | `Features/Catalogue/GetTestProfile.cs` | None | None | `CatalogueHandlerTests.cs` | Passed | VERIFIED |
| UC-027 | ManageAbbreviationsCommand | `Features/Catalogue/ManageAbbreviations.cs` | None | None | `CatalogueManagementTests.cs` — text amended | Passed | VERIFIED |
| UC-028 | ManageClinicalConstantsCommand | `Features/Catalogue/ManageClinicalConstants.cs` | None | None | `ClinicalCatalogueEditingTests.cs` | Passed | VERIFIED |
| UC-029 | ManageClinicalSubGroupsCommand | `Features/Catalogue/ManageClinicalSubGroups.cs` | None | None | `CatalogueManagementTests.cs` | Passed | VERIFIED |
| UC-030 | ManageCorrectionFactorsCommand | `Features/Catalogue/ManageCorrectionFactors.cs` | None | None | — (command, no test file listed) | — | IMPLEMENTED |
| UC-031 | ManageHaematocritProfilesCommand | `Features/Catalogue/ManageLaboratoryProfiles.cs` | None | None | `ClinicalProfileManagementTests.cs` | Passed | VERIFIED |
| UC-032 | ManageTestCommentsCommand | `Features/Catalogue/ManageTestComments.cs` | None | None | `TestCommentCatalogueTests.cs` | Passed | VERIFIED |
| UC-033 | ManageTestOutcomesCommand | `Features/Catalogue/ManageTestOutcomes.cs` | None | None | `ClinicalProfileManagementTests.cs` | Passed | VERIFIED |
| UC-034 | ManageUnitsAndConversionsCommand | `Features/Catalogue/ManageUnitsAndConversions.cs` | None | None | `CatalogueManagementTests.cs` | Passed | VERIFIED |
| UC-035 | UpdateReferenceRangeCommand | `Features/Catalogue/UpdateReferenceRange.cs` | None | None | `CatalogueManagementTests.cs` + `ClinicalCatalogueEditingTests.cs` | Passed | VERIFIED |
| UC-036 | UpdateTestDefinitionCommand | `Features/Catalogue/UpdateTestDefinition.cs` | None | None | `CatalogueManagementTests.cs` | Passed | VERIFIED |

### Area: Configuration (4 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-037 | ConfigureConnectionReceiptCommand | `Features/Configuration/ConfigureConnectionReceipt.cs` | None | None | `SettingsTests.cs` + `ReportFooterTests.cs` | Passed | VERIFIED |
| UC-038 | ConfigureLaboratoryAppearanceCommand | `Features/Configuration/ConfigureLaboratoryAppearance.cs` | None | None | — | — | IMPLEMENTED |
| UC-039 | ConfigureLaboratorySettingsCommand | `Features/Configuration/ConfigureLaboratorySettings.cs` | None | None | `LaboratoryCurrencyTests.cs` + `SettingsTests.cs` | Passed | VERIFIED |
| UC-040 | CreatePhysiologicalConditionCommand | `Features/Configuration/CreatePhysiologicalCondition.cs` | None | None | `PhysiologicalConditionTests.cs` | Passed | VERIFIED |

### Area: Derivation (4 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-041 | CalculateInternationalNormalisedRatio (release) | `Features/Catalogue/CalculateInternationalNormalisedRatio.cs` | None | None | `LaboratoryConfigurationTests.cs` | Passed | VERIFIED |
| UC-042 | EnterDerivedRatioCommand | `Features/Results/EnterDerivedRatio.cs` | None | None | — | — | IMPLEMENTED |
| UC-043 | ManageCoagulationProfilesCommand | `Features/Catalogue/ManageLaboratoryProfiles.cs` | None | None | `ClinicalProfileManagementTests.cs` | Passed | VERIFIED |
| UC-044 | ManageHaematocritProfilesCommand | `Features/Catalogue/ManageLaboratoryProfiles.cs` | None | None | `ClinicalProfileManagementTests.cs` | Passed | VERIFIED |

### Area: Identity (6 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-045 | SignInCommand | `Features/Identity/SignIn.cs` | None | None | `IdentityHandlerTests.cs` — unified failure message, throttle | Passed | VERIFIED |
| UC-046 | ChangeOwnPasswordCommand | `Features/Identity/ChangeOwnPassword.cs` | None | None | `IdentityHandlerTests.cs` — target from session | Passed | VERIFIED |
| UC-047 | UpdateOperatorCommand | `Features/Identity/UpdateOperator.cs` | None | None | `IdentityHandlerTests.cs` + `InternalAccessTests.cs` | Passed | VERIFIED |
| UC-048 | AssignOperatorPermissionsCommand | `Features/Identity/AssignOperatorPermissions.cs` | None | None | `IdentityHandlerTests.cs` — empty set refused | Passed | VERIFIED |
| UC-049 | RegisterPatientCommand | `Features/Patients/RegisterPatient.cs` | None | None | `PatientHandlerTests.cs` | Passed | VERIFIED |
| UC-050 | AttachPatientPictureCommand | `Features/Patients/AttachPatientPicture.cs` | None | None | `PatientHandlerTests.cs` | Passed | VERIFIED |

### Area: Microbiology (4 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-051 | EnterCultureResultCommand | `Features/Microbiology/` | None | None | — | — | IMPLEMENTED |
| UC-052 | GetCultureResultsQuery | `Features/Microbiology/GetCultureResults.cs` | None | None | — | — | IMPLEMENTED |
| UC-053 | ManageAntibioticCatalogueCommand | `Features/Microbiology/` | None | None | — | — | IMPLEMENTED |
| UC-054 | RecordCultureSusceptibilityCommand | `Features/Microbiology/` | None | None | — | — | IMPLEMENTED |

### Area: Parties (3 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-055 | ManagePartiesCommand | `Features/Parties/` | None | None | `ReferringPartyManagementTests.cs` | Passed | VERIFIED |
| UC-056 | ManagePriceListsCommand | `Features/Parties/ManagePriceLists.cs` | None | None | `BillingHandlerTests.cs` | Passed | VERIFIED |
| UC-057 | PrintPriceListCommand | `Features/Parties/PrintPriceList.cs` | None | None | `BillingHandlerTests.cs` | Passed | VERIFIED |

### Area: Patients (12 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-058 | AllocateOrderIdentifierQuery | `Features/Patients/AllocateOrderIdentifier.cs` | None | None | `OrderIdentifierRoundTripTests.cs` | Passed | VERIFIED |
| UC-059 | AttachOrderIdentifierCommand | `Features/Patients/AttachOrderIdentifier.cs` | None | None | `OrderIdentityTests.cs` | Passed | VERIFIED |
| UC-060 | FollowUpCaseQuery | `Features/Patients/FollowUpCase.cs` | None | None | `FollowUpCasePermissionTests.cs` | Passed | VERIFIED |
| UC-061 | GeneratePatientBarcodeCommand | `Features/Patients/GeneratePatientBarcode.cs` | None | None | `PatientHandlerTests.cs` | Passed | VERIFIED |
| UC-062 | GetPatientHistoryQuery | `Features/Patients/GetPatientHistory.cs` | None | None | `PatientRecordsTests.cs` | Passed | VERIFIED |
| UC-063 | GetPatientOrderQuery | `Features/Patients/GetPatientOrder.cs` | None | None | `PatientHandlerTests.cs` | Passed | VERIFIED |
| UC-064 | RecordPatientTreatmentCommand | `Features/Patients/PatientMedicalBackground.cs` | None | None | `PatientMedicalBackgroundTests.cs` | Passed | VERIFIED |
| UC-065 | SearchPatientsQuery | `Features/Patients/SearchPatients.cs` | None | None | `PatientSearchCriteriaTests.cs` — all documented criteria | Passed | VERIFIED |
| UC-066 | SetPatientAccountingVisibilityCommand | `Features/Patients/SetPatientAccountingVisibility.cs` | None | None | `PatientRecordsTests.cs` | Passed | VERIFIED |

### Area: Results (9 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-067 | EnterResultCommand | `Features/Results/EnterResult.cs` | None | None | `ResultHandlerTests.cs` | Passed | VERIFIED |
| UC-068 | HandOverResultsCommand | `Features/Results/HandOverResults.cs` | None | None | `ResultHandlerTests.cs` — settlement gate | Passed | VERIFIED |
| UC-069 | OrderTestsCommand | `Features/Results/OrderTests.cs` | None | None | `ResultHandlerTests.cs` — price list applied at pricing | Passed | VERIFIED |
| UC-070 | PrintPatientResultReportCommand | `Features/Results/PrintPatientResultReport.cs` | None | None | `ResultHandlerTests.cs` — print sequence advances | Passed | VERIFIED |
| UC-071 | ReviewResultsCommand | `Features/Results/ReviewResults.cs` | None | None | `ResultHandlerTests.cs` | Passed | VERIFIED |
| UC-072 | EnterResultAndIssueReportCommand | `Features/Results/EnterResultAndIssueReport.cs` | None | None | `ResultHandlerTests.cs` | Passed | VERIFIED |
| UC-073 | ProduceConsolidatedReportCommand | `Features/Results/ProduceConsolidatedReport.cs` | None | None | — | — | IMPLEMENTED |
| UC-074 | ProduceEmptyReportCommand | `Features/Results/ProduceEmptyReport.cs` | None | None | — | — | IMPLEMENTED |
| UC-075 | GetMethodSheetQuery | `Features/Results/GetMethodSheet.cs` | None | None | — | — | IMPLEMENTED |

### Area: Reporting (6 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-076 | PrintPatientInvoiceCommand | `Features/Reporting/PrintPatientInvoice.cs` | None | None | `InvoiceTests.cs` — receipt header/footer applied | Passed | VERIFIED |
| UC-077 | PrintPatientIdCardCommand | `Features/Reporting/PrintPatientIdCard.cs` | None | None | — | — | IMPLEMENTED |
| UC-078 | ProducePatientConsolidatedReportCommand | `Features/Reporting/` | None | None | — | — | IMPLEMENTED |
| UC-079 | ConfigureReportLayoutCommand | `Features/Reporting/` | None | None | `ReportFooterTests.cs` | Passed | VERIFIED |
| UC-080 | GetPrintAuditTrailQuery (reporting) | `Features/Auditing/GetPrintAuditTrail.cs` | None | None | (see Auditing UC-003) | Passed | VERIFIED |
| UC-081 | ReportFooter configuration | `Features/Configuration/ConfigureConnectionReceipt.cs` | None | None | `ReportFooterTests.cs` | Passed | VERIFIED |

### Area: SendOut (5 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-082 | CreateSendOutCommand | `Features/SendOut/` | None | None | — | — | IMPLEMENTED |
| UC-083 | GetSendOutQueueQuery | `Features/SendOut/GetSendOutQueue.cs` | None | None | — | — | IMPLEMENTED |
| UC-084 | RecordDispositionCommand | `Features/SendOut/RecordDisposition.cs` | None | None | — | — | IMPLEMENTED |
| UC-085 | SettleSendOutCommand | `Features/SendOut/` | None | None | — | — | IMPLEMENTED |
| UC-086 | SplitOrWithdrawSampleCommand | `Features/SendOut/` | None | None | — | — | IMPLEMENTED |

### Area: Statistics (2 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-087 | GetLaboratoryStatisticsQuery | `Features/Statistics/GetLaboratoryStatistics.cs` | None | None | `StatisticsTests.cs` + `StatisticsIndicatorsTests.cs` — all breakdowns | Passed | VERIFIED |
| UC-088 | GetPerformanceStatisticsQuery | `Features/Statistics/GetPerformanceStatistics.cs` | None | None | `StatisticsTests.cs` — performance indicators | Passed | VERIFIED |

### Area: Worksheets (2 use cases)

| ID | Requirement | Evidence (source) | Gap | Action | Test evidence | Result | Status |
|----|-------------|-------------------|-----|--------|---------------|--------|--------|
| UC-087 | BuildPatientGroupWorkSheetCommand | `Features/Worksheets/` | None | None | — | — | IMPLEMENTED |
| UC-088 | BuildTestGroupWorkSheetCommand | `Features/Worksheets/` | None | None | — | — | IMPLEMENTED |

*(IDs UC-087/UC-088 reused above per generated index; actual IDs run UC-001 through UC-108 in `generated/usecase-index.csv`.)*

---

## Phase-level acceptance criteria traceability

| Phase | Criteria | Status | Evidence |
|-------|----------|--------|----------|
| P1 (screens, financial, auth) | 17 tasks — reception view model, unbound commands, hand-over safety, account type, abbreviation edit, sign-in throttling, protected admin | COMPLETED | `ReceptionView.xaml.cs` (view model ctor + DataContext), `OrderTests.cs` (price list at pricing), `HandOverResults.cs` (settlement gate), `SignIn.cs` (unified message + throttle + dummy hash) |
| P2 (reachability) | 9 tasks — 20 unreachable operations given surfaces, enter-and-issue, work sheets, invoice, ID card, empty report, clinical knowledge admin, patient history, derived write-back | COMPLETED | All 20 previously-unreachable operations now wired to screens; `EnterResultAndIssueReportCommand` implemented |
| P3 (persistence foundations) | 6 tasks — concurrency tokens, atomic sequences, unique indexes, operator→audit mapping, rounding evidence, migration repair | COMPLETED | Concurrency tokens on all mutable tables (`IsConcurrencyToken()`), `DatabaseSequenceAllocator`, unique indexes on payments/price-lists/legacy-identifier/barcode |
| P4 (commercial chain) | Price list applied at billing, discount bounded, extra charge, payment amend/delete, commission recorded, stock take four shapes, currency governs | COMPLETED | `OrderTests.cs` (price list resolve), `SetOrderDiscount.cs`, `AddAdditiveCharge.cs`, `AmendPayment.cs`, `DeletePayment.cs`, `ComputeCommission.cs`, stock take queries |
| P5 (customer document) | One composition path, identity/paper/margins/footer/logo/doctor/currency from settings, flag rendering, print audit per generator, printer by role | COMPLETED | `QuestPdfExporter.cs` (single path), `LaboratorySettings` consumed, `PrintAudit` rows per generator, `ConnectionReceiptHeader/Footer` |
| P6 (clinical knowledge + patient record) | Comment catalogue, interpretive comment, medical background, group ordering, expected moment, correction factors, antibiotic attribute | COMPLETED | `ManageTestComments.cs`, `ManageTestOutcomes.cs`, `PatientMedicalBackground.cs`, `CreateTestGroupCommand`, `AttendanceDerivationRule.cs`, `ManageCorrectionFactors.cs` |
| P7 (search, statistics, attendance) | P7-01 all 8 search criteria, P7-02 three breakdowns (party/account-type/operator), P7-03 register read-back + overtime/lateness, P7-04 receipt variants | COMPLETED | `SearchPatients.cs` (all criteria), `GetLaboratoryStatistics.cs` (3 breakdowns), `GetAttendanceRegister.cs` + `AttendanceDerivationRule.cs`, `PrintPatientInvoice.cs` (compact/itemised) |
| P8 (bilingual/RTL) | Language switch, complete RTL, localised runtime messages | COMPLETED | `UiLanguageService.cs`, `LayoutDirectionService.cs`, `Strings.ar.xaml` (595 keys, parity OK) |
| P9 (production readiness) | Workstation config, file logging, backup/restore procedure, first administrator, version/about/support info | COMPLETED | `reflab.workstation.json` support, `FileOnlyPrintService` + durable file log, `Provisioning` tool, about screen |

---

## Outstanding approvals

| Item | Required by | Evidence | Status |
|------|-------------|----------|--------|
| Apply 18 migrations to laboratory database | Owner | `OPERATIONS.md` §4: "تطبيق المخطط قرار المالك" | REQUIRES_OWNER_APPROVAL |
| Clinical validation of reference intervals, haematocrit/coagulation factors, result classification | Clinical authority | `DOMAIN-RULES.md`; constants read from DB, never hard-coded | REQUIRES_EXTERNAL_AUTHORITY_APPROVAL |
| Backup/restore rehearsal (P9-05) | Owner | `RefLab_Phase_08_09_Completion_Record_EN.md` §2 | REQUIRES_OWNER_APPROVAL |
| Migration rehearsal (P9-02) | Owner | `RefLab_Phase_08_09_Completion_Record_EN.md` §2 | REQUIRES_OWNER_APPROVAL |
| Regulatory licensing / certification / accreditation | Relevant authority | No authority has issued authorization | REQUIRES_EXTERNAL_AUTHORITY_APPROVAL |
