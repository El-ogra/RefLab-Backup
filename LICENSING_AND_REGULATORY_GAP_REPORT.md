# LICENSING_AND_REGULATORY_GAP_REPORT — RefLab

**Date:** 2026-12-28  
**Baseline:** `main` @ `0d97d29541fb91d37d6e79eb7ec0b35aa8b0a7a8`  
**Prepared by:** Lead Software Engineering Execution Agent

---

## 1. Applicable regulatory framework — not established

This agent has **not identified** any specific regulatory framework, jurisdiction, standards body, or licensing authority from the project owner's instructions or from verified authoritative documentation within this repository. The following have **not** been established:

| Item | Status | Evidence |
|------|--------|----------|
| Applicable regulatory framework | Not identified | No owner instruction specifies a jurisdiction or framework (e.g., CLIA, CAP, ISO 15189, GDPR, HIPAA, EMA, FDA) |
| Jurisdiction | Not identified | No owner instruction specifies country/region |
| Applicable standards | Not identified | No owner instruction specifies standards |
| Licensing authority | Not identified | No owner instruction identifies a licensing body |
| Certification body | Not identified | No owner instruction identifies a certifier |
| Accreditation body | Not identified | No owner instruction identifies an accreditor |

**This agent makes no claim that RefLab is licensed, certified, accredited, or officially approved by any authority.** No such authorization has been issued or evidenced.

## 2. Licensing of software components (verified)

| Component | License | Source | Status |
|-----------|---------|--------|--------|
| .NET 8 / WPF / EF Core | Microsoft .NET license | `global.json` (8.0.428) | Compliant (SDK installed) |
| MediatR | 12.x — requires commercial license for 13+ | `CONVENTIONS.md` §5; `README.md` §6 | Compliant (12.x pinned) |
| FluentValidation | Open source | `RefLab.Application.csproj` | Compliant |
| QuestPDF | Commercial (per-seat/OEM) | `RefLab.Infrastructure.csproj` | Requires owner license confirmation |
| CommunityToolkit.Mvvm | MIT/Open source | `RefLab.Presentation.csproj` | Compliant |
| xUnit | MIT/Open source | Test projects | Compliant |
| SQL Server | Microsoft license | Owner's infrastructure | Owner's responsibility |

**QuestPDF** requires a commercial license. The owner must confirm a valid QuestPDF license covers production use.

## 3. Verified compliance evidence

| Area | Evidence | Status |
|------|----------|--------|
| No SMS messaging (EX-1) | `B5` architecture guard test passes; no SMS/telephony packages | VERIFIED |
| No multi-branch (EX-2) | `B6` architecture guard test passes; no branch columns/entities | VERIFIED |
| No analyzer integration (EX-3) | No analyzer protocol/code in `src/` | VERIFIED |
| No external result sharing (EX-4) | No e-mail/HTTP/portal delivery in `src/` | VERIFIED |
| MediatR 12.x (no commercial 13+) | `global.json`/project references pin 12.x; `CONVENTIONS.md` §5 | VERIFIED |
| Domain layer has no package references | `RefLab.Domain.csproj` — zero `PackageReference` | VERIFIED (`Domain_references_only_the_base_class_library`) |
| Arabic strings from verified source only | `B9` guard test; 595 keys, dictionary parity OK | VERIFIED |
| `.NET 8` target framework unchanged | `global.json` 8.0.428; all projects target net8.0 | VERIFIED |

## 4. Missing compliance evidence

| Evidence | Required for | Owner action |
|----------|--------------|--------------|
| Regulatory framework identification | Any compliance claim | Owner to specify jurisdiction/framework |
| Clinical validation of reference intervals | Clinical safety certification | Clinical authority |
| QuestPDF production license | Commercial deployment | Owner to confirm license |
| SQL Server production license | Database deployment | Owner to confirm license |
| Backup/restore procedure and rehearsal | Operational compliance | Owner (P9-05) |
| Penetration test / security audit | Security certification | External authority |
| Installation/deployment validation | Operational acceptance | Owner |

## 5. Outstanding approvals

| Approval type | Required by | Evidence needed | Status |
|---------------|-------------|-----------------|--------|
| Owner authorization for migration application | Owner | 18 generated migrations; none applied | REQUIRES_OWNER_APPROVAL |
| Owner authorization for production deployment | Owner | Installer project built and tested (8 tests pass) | REQUIRES_OWNER_APPROVAL |
| Clinical validation of clinical logic | Clinical authority | Reference intervals, haematocrit/ISI factors, Westgard rule | REQUIRES_EXTERNAL_AUTHORITY_APPROVAL |
| Regulatory licensing / certification / accreditation | Relevant authority | Framework and jurisdiction not yet identified | REQUIRES_EXTERNAL_AUTHORITY_APPROVAL |
| QuestPDF commercial license confirmation | Owner | Valid QuestPDF license for production | REQUIRES_OWNER_CONFIRMATION |

## 6. Statement

**RefLab is not licensed, certified, accredited, or officially approved by any regulatory authority.** This agent has not identified any applicable regulatory framework from the owner's instructions or repository documentation. All statements in this report are limited to software-engineering and technical-verification evidence; no regulatory compliance claim is made or implied.
