---
title: "EventId block registry"
layout: default
nav_exclude: true
---

# EventId block registry

This is a reference page (Diátaxis: reference) for a contributor or agent who needs to know which EventId ranges exist, which blocks plans have reserved and where the next block goes. The rule that governs it is the "10000+ zone" amendment of [ADR-021](../architecture/adr/021-eventid-uniqueness-enforcement.md); the summary for day-to-day work is section 7 of [AGENTS.md](../../AGENTS.md).

The page is read by a test. `tests/Encina.UnitTests/Testing/Architecture/EventIdRegistryAgreementTests.cs` parses the two tables whose header rows are `Name | Block | Area | Zone` and `Block | Area | Owner | Status`, and fails when they disagree with `src/Encina/Diagnostics/EventIdRanges.cs`. Keep one row per line and no pipe character inside a cell. The test also parses the table "Current block of each area" (header `Area | Base | Current block | Free from`) and fails when a Current block points past a block with free ids; the extent of an area is the highest id of any range in `EventIdRanges.cs` or of any registered or reserved block row inside the area. Every other table on this page has a different header and is not parsed.

The git-ignored snapshot `artifacts/decisions/plan-batch/eventid-blocks.md` was the source of this registry. It is not the registry any more; this page is.

## The five agreement rules

`EventIdRegistryAgreementTests` enforces these rules on every run of `Encina.UnitTests`:

1. Every range in `EventIdRanges.cs` appears in the registered table with the same bounds.
2. Every registry row with status `registered` matches a range in `EventIdRanges.cs` with the same bounds.
3. Reserved blocks (status `reserved` and `reserved-pre-zone`) do not overlap any registered range.
4. Reserved blocks do not overlap each other.
5. Nothing is below 10000 unless it is a historical registered range (Zone `historical`) or a block with status `reserved-pre-zone`. A range is historical only when its exact name is in the `HistoricalRangeNames` allow-list of `tests/Encina.UnitTests/Testing/Architecture/EventIdRegistryAgreementTests.cs`; the Zone label alone is not trusted, and adding a name is a visible code change. Free gaps below 10000 are not listed on this page and are not allocatable; this page is the place to read free space only for the 10000+ zone.

## How to add a block

1. Pick the next free packed 50 or 100 id slot of your area, starting at the first free id of the tail of its current block ("Free from" in "Current block of each area"; the rule is in the ADR-021 amendments). Open the next 1000 block only when the tail is full, and update that table in the same pull request. "Free from" counts only registry rows, so before picking the slot also search `docs/plans` for claims inside the tail and take the first slot that neither the registry nor any plan claims (the search command is under "Current block of each area"; it is required until the plan claims are registered as rows).
2. Add a row to the "Blocks" table with status `reserved` (a plan) or `registered` (code).
3. When the code lands, register the range in `EventIdRanges.cs` in the same pull request, add the row to the "Registered ranges" table with Zone `zone`, and set the block row to `registered`.
4. Run `dotnet test tests\Encina.UnitTests\Encina.UnitTests.csproj --filter "FullyQualifiedName~EventIdRegistryAgreementTests"` and the architecture tests (`EncinaEventIdAllocationTests`).

## Current block of each area

The current block of an area is the first 1000 block of the area that still has free ids after the area's #4007 migration extent; the unused tail of a partly used block is filled first (ADR-021 amendment of 2026-12-03, #4790). "Free from" is the first free id of that block. A plan claims the next free packed 50 or 100 id slot starting at "Free from", and opens the next block only when the tail is full, updating this table in the same pull request.

| Area | Base | Current block | Free from |
| --- | --- | --- | --- |
| Core and messaging | 10000 | 12000-12999 | 12200 |
| Database | 20000 | 20000-20999 | 20650 |
| Caching | 30000 | 30000-30999 | 30350 |
| Transports | 40000 | 40000-40999 | 40550 |
| Security and compliance | 50000 | 52000-52999 | 52350 |
| Observability and platform | 60000 | 60000-60999 | 60350 |
| Testing and tooling | 70000 | 70000-70999 | 70050 |
| Cloud and integration | 80000 | 80000-80999 | 80150 |

"Free from" counts only registry rows, but plans on `main` already claim ids inside the tails (in Core and messaging they claim almost all of 12200-12999, for example the claim of #340 at 12200). So before picking a slot, also search `docs/plans` for claims inside the area's tail and take the first slot that neither the registry nor any plan claims. Until the plan claims are registered as registry rows, that search is required. For Core and messaging:

```powershell
Get-ChildItem docs/plans -Recurse -Filter *.md | Select-String -Pattern '\b12[2-9]\d\d\b'
```

Change the pattern to the area's tail:

| Area | Pattern |
| --- | --- |
| Core and messaging | `\b12[2-9]\d\d\b` |
| Database (from 20650) | `\b20[6-9]\d\d\b` |
| Caching | `\b30[3-9]\d\d\b` |
| Transports | `\b40[5-9]\d\d\b` |
| Security and compliance | `\b52[3-9]\d\d\b` |
| Observability and platform | `\b60[3-9]\d\d\b` |
| Testing and tooling | `\b700[5-9]\d\b\|\b70[1-9]\d\d\b` |
| Cloud and integration | `\b80[1-9]\d\d\b` |

A hit of a 5-digit id is a candidate claim to read, not automatically a claim.

## Registered ranges

Every field of `EventIdRanges.cs`. Zone is `historical` below 10000 and `zone` in the 10000+ zone. The Area column of a historical range is the target area for the migration into the zone scheme (issue #4007). The table follows the migration order of the map below: rows are grouped by target area and sub-issue, not by old block.

| Name | Block | Area | Zone |
| --- | --- | --- | --- |
| Core | 10000-10099 | Core and messaging | zone |
| DomainModelingRepository | 10100-10199 | Core and messaging | zone |
| DomainModelingUnitOfWork | 10200-10299 | Core and messaging | zone |
| DomainModelingBulkOperations | 10300-10399 | Core and messaging | zone |
| DomainModelingSpecification | 10400-10499 | Core and messaging | zone |
| DomainModelingAudit | 10500-10599 | Core and messaging | zone |
| Tenancy | 10600-10699 | Core and messaging | zone |
| DomainModelingDomainEvents | 11250-11299 | Core and messaging | zone |
| TenancyAspNetCore | 11750-11799 | Core and messaging | zone |
| ModuleIsolation | 10700-10799 | Core and messaging | zone |
| MessagingOutbox | 10800-10899 | Core and messaging | zone |
| MessagingInbox | 10900-10999 | Core and messaging | zone |
| MessagingSaga | 11000-11099 | Core and messaging | zone |
| MessagingScheduling | 11100-11199 | Core and messaging | zone |
| IdGeneration | 12100-12199 | Core and messaging | zone |
| Messaging | 11550-11749 | Core and messaging | zone |
| MessagingRecoverability | 12050-12099 | Core and messaging | zone |
| MessagingEncryption | 11200-11249 | Core and messaging | zone |
| Cdc | 11800-11899 | Core and messaging | zone |
| CdcSqlServer | 11900-11949 | Core and messaging | zone |
| CdcDebezium | 11950-11999 | Core and messaging | zone |
| CdcMySql | 12000-12049 | Core and messaging | zone |
| AuditMarten | 11300-11349 | Core and messaging | zone |
| Marten | 11350-11549 | Core and messaging | zone |
| EntityFrameworkCoreSoftDelete | 20000-20099 | Database | zone |
| EntityFrameworkCoreQueryCache | 20100-20149 | Database | zone |
| EntityFrameworkCore | 20150-20249 | Database | zone |
| MongoDB | 20250-20349 | Database | zone |
| ADOSqlServer | 20350-20399 | Database | zone |
| ADOPostgreSQL | 20400-20449 | Database | zone |
| ADOMySQL | 20450-20499 | Database | zone |
| DapperSqlServer | 20500-20549 | Database | zone |
| DapperPostgreSQL | 20550-20599 | Database | zone |
| DapperMySQL | 20600-20649 | Database | zone |
| Caching | 30000-30049 | Caching | zone |
| CachingMemory | 30050-30099 | Caching | zone |
| CachingRedis | 30100-30149 | Caching | zone |
| CachingHybrid | 30150-30199 | Caching | zone |
| DistributedLockInMemory | 30200-30249 | Caching | zone |
| DistributedLockRedis | 30250-30299 | Caching | zone |
| DistributedLockSqlServer | 30300-30349 | Caching | zone |
| RabbitMQ | 40000-40049 | Transports | zone |
| Kafka | 40050-40099 | Transports | zone |
| NATS | 40100-40149 | Transports | zone |
| MQTT | 40150-40199 | Transports | zone |
| AzureServiceBus | 40200-40249 | Transports | zone |
| AmazonSQS | 40250-40299 | Transports | zone |
| RedisPubSub | 40300-40349 | Transports | zone |
| InMemory | 40350-40399 | Transports | zone |
| GRpc | 40400-40449 | Transports | zone |
| GraphQL | 40450-40499 | Transports | zone |
| SignalR | 40500-40549 | Transports | zone |
| Sanitization | 50000-50099 | Security and compliance | zone |
| SecurityAuditRead | 50100-50199 | Security and compliance | zone |
| SecurityAudit | 50200-50299 | Security and compliance | zone |
| Security | 50600-50649 | Security and compliance | zone |
| SecurityPII | 8010-8029 | Security and compliance | historical |
| SecuritySecrets | 50300-50399 | Security and compliance | zone |
| SecuritySecretsAzureKeyVault | 50400-50449 | Security and compliance | zone |
| SecuritySecretsAwsSecretsManager | 50450-50499 | Security and compliance | zone |
| SecuritySecretsHashiCorpVault | 50500-50549 | Security and compliance | zone |
| SecuritySecretsGoogleCloudSecretManager | 50550-50599 | Security and compliance | zone |
| SecurityABAC | 51550-51649 | Security and compliance | zone |
| SecurityAntiTampering | 51650-51749 | Security and compliance | zone |
| SecurityBreakTheGlass | 52300-52349 | Security and compliance | zone |
| ComplianceGDPR | 8100-8199 | Security and compliance | historical |
| ComplianceConsent | 8200-8299 | Security and compliance | historical |
| ComplianceDSR | 8300-8349 | Security and compliance | historical |
| ComplianceLawfulBasis | 8350-8399 | Security and compliance | historical |
| ComplianceAnonymization | 8400-8449 | Security and compliance | historical |
| MartenGDPRCryptoShredding | 8450-8499 | Security and compliance | historical |
| ComplianceRetention | 8500-8599 | Security and compliance | historical |
| ComplianceDataResidency | 8600-8699 | Security and compliance | historical |
| ComplianceBreachNotification | 8700-8799 | Security and compliance | historical |
| ComplianceDPIA | 8800-8899 | Security and compliance | historical |
| CompliancePrivacyByDesign | 8900-8949 | Security and compliance | historical |
| ComplianceNIS2 | 9200-9299 | Security and compliance | historical |
| ComplianceCrossBorderTransfer | 9300-9399 | Security and compliance | historical |
| ComplianceProcessorAgreements | 9400-9499 | Security and compliance | historical |
| ComplianceAIAct | 9500-9599 | Security and compliance | historical |
| ComplianceAttestation | 9600-9699 | Security and compliance | historical |
| AspNetCore | 200-249 | Observability and platform | historical |
| OpenTelemetry | 7000-7099 | Observability and platform | historical |
| Polly | 3900-3949 | Observability and platform | historical |
| ExtensionsResilience | 3950-3999 | Observability and platform | historical |
| Hangfire | 4000-4049 | Observability and platform | historical |
| Quartz | 4050-4099 | Observability and platform | historical |
| Testing | 250-299 | Testing and tooling | historical |
| Refit | 4650-4699 | Cloud and integration | historical |
| AwsLambda | 4700-4749 | Cloud and integration | historical |
| AzureFunctions | 4750-4799 | Cloud and integration | historical |

## Migration map (issue #4007)

The 91 historical ranges move into the zone in the merge order of the #4007 sub-issues (CM-1 to CM-6, DB-1, DB-2, CA-1, CA-2, TR-1, TR-2, SC-1 to SC-6, OP-1, OP-2, TT-CI). Until a sub-issue lands, its fields keep their old values and the target is held by a `reserved` row in "Blocks" whose owner is `#4007 <Name> (<sub-issue>)`. Use this table to translate ids found in historical logs, plans and knowledge records. ProcessorAgreements starts at 52000 so that it does not straddle the 51999 boundary; the 50 ids at 51950-51999 stay unused.

| Name | Old range | New range | Sub-issue |
| --- | --- | --- | --- |
| Core | 100-199 | 10000-10099 | CM-1 |
| DomainModelingRepository | 1100-1199 | 10100-10199 | CM-2 |
| DomainModelingUnitOfWork | 1200-1299 | 10200-10299 | CM-2 |
| DomainModelingBulkOperations | 1300-1399 | 10300-10399 | CM-2 |
| DomainModelingSpecification | 1400-1499 | 10400-10499 | CM-2 |
| DomainModelingAudit | 1600-1699 | 10500-10599 | CM-2 |
| Tenancy | 1800-1899 | 10600-10699 | CM-2 |
| DomainModelingDomainEvents | 2500-2549 | 11250-11299 | CM-2 |
| TenancyAspNetCore | 3850-3899 | 11750-11799 | CM-2 |
| ModuleIsolation | 1900-1999 | 10700-10799 | CM-3 |
| MessagingOutbox | 2000-2099 | 10800-10899 | CM-3 |
| MessagingInbox | 2100-2199 | 10900-10999 | CM-3 |
| MessagingSaga | 2200-2299 | 11000-11099 | CM-3 |
| MessagingScheduling | 2300-2399 | 11100-11199 | CM-3 |
| IdGeneration | 8030-8099 | 12100-12199 | CM-3 |
| Messaging | 2800-2999 | 11550-11749 | CM-4 |
| MessagingRecoverability | 5450-5499 | 12050-12099 | CM-4 |
| MessagingEncryption | 2450-2499 | 11200-11249 | CM-5 |
| Cdc | 4800-4899 | 11800-11899 | CM-5 |
| CdcSqlServer | 4900-4949 | 11900-11949 | CM-5 |
| CdcDebezium | 4950-4999 | 11950-11999 | CM-5 |
| CdcMySql | 5400-5449 | 12000-12049 | CM-5 |
| AuditMarten | 2550-2599 | 11300-11349 | CM-6 |
| Marten | 2600-2799 | 11350-11549 | CM-6 |
| EntityFrameworkCoreSoftDelete | 1500-1599 | 20000-20099 | DB-1 |
| EntityFrameworkCoreQueryCache | 2400-2449 | 20100-20149 | DB-1 |
| EntityFrameworkCore | 3000-3099 | 20150-20249 | DB-1 |
| MongoDB | 3100-3199 | 20250-20349 | DB-2 |
| ADOSqlServer | 3200-3249 | 20350-20399 | DB-2 |
| ADOPostgreSQL | 3250-3299 | 20400-20449 | DB-2 |
| ADOMySQL | 3300-3349 | 20450-20499 | DB-2 |
| DapperSqlServer | 3350-3399 | 20500-20549 | DB-2 |
| DapperPostgreSQL | 3400-3449 | 20550-20599 | DB-2 |
| DapperMySQL | 3450-3499 | 20600-20649 | DB-2 |
| Caching | 3500-3549 | 30000-30049 | CA-1 |
| CachingMemory | 3550-3599 | 30050-30099 | CA-1 |
| CachingRedis | 3600-3649 | 30100-30149 | CA-1 |
| CachingHybrid | 3650-3699 | 30150-30199 | CA-1 |
| DistributedLockInMemory | 3700-3749 | 30200-30249 | CA-2 |
| DistributedLockRedis | 3750-3799 | 30250-30299 | CA-2 |
| DistributedLockSqlServer | 3800-3849 | 30300-30349 | CA-2 |
| RabbitMQ | 4100-4149 | 40000-40049 | TR-1 |
| Kafka | 4150-4199 | 40050-40099 | TR-1 |
| NATS | 4200-4249 | 40100-40149 | TR-1 |
| MQTT | 4250-4299 | 40150-40199 | TR-1 |
| AzureServiceBus | 4300-4349 | 40200-40249 | TR-1 |
| AmazonSQS | 4350-4399 | 40250-40299 | TR-1 |
| RedisPubSub | 4400-4449 | 40300-40349 | TR-2 |
| InMemory | 4450-4499 | 40350-40399 | TR-2 |
| GRpc | 4500-4549 | 40400-40449 | TR-2 |
| GraphQL | 4550-4599 | 40450-40499 | TR-2 |
| SignalR | 4600-4649 | 40500-40549 | TR-2 |
| Sanitization | 1-99 | 50000-50099 | SC-1 |
| SecurityAuditRead | 1700-1799 | 50100-50199 | SC-1 |
| SecurityAudit | 5000-5099 | 50200-50299 | SC-1 |
| Security | 8000-8009 | 50600-50649 | SC-1 |
| SecurityPII | 8010-8029 | 50650-50699 | SC-1 |
| SecuritySecrets | 5100-5199 | 50300-50399 | SC-2 |
| SecuritySecretsAzureKeyVault | 5200-5249 | 50400-50449 | SC-2 |
| SecuritySecretsAwsSecretsManager | 5250-5299 | 50450-50499 | SC-2 |
| SecuritySecretsHashiCorpVault | 5300-5349 | 50500-50549 | SC-2 |
| SecuritySecretsGoogleCloudSecretManager | 5350-5399 | 50550-50599 | SC-2 |
| SecurityABAC | 9000-9099 | 51550-51649 | SC-3 |
| SecurityAntiTampering | 9100-9199 | 51650-51749 | SC-3 |
| SecurityBreakTheGlass | 9750-9799 | 52300-52349 | SC-3 |
| ComplianceGDPR | 8100-8199 | 50700-50799 | SC-4 |
| ComplianceConsent | 8200-8299 | 50800-50899 | SC-4 |
| ComplianceDSR | 8300-8349 | 50900-50949 | SC-4 |
| ComplianceLawfulBasis | 8350-8399 | 50950-50999 | SC-4 |
| ComplianceAnonymization | 8400-8449 | 51000-51049 | SC-4 |
| MartenGDPRCryptoShredding | 8450-8499 | 51050-51099 | SC-4 |
| ComplianceRetention | 8500-8599 | 51100-51199 | SC-5 |
| ComplianceDataResidency | 8600-8699 | 51200-51299 | SC-5 |
| ComplianceBreachNotification | 8700-8799 | 51300-51399 | SC-5 |
| ComplianceDPIA | 8800-8899 | 51400-51499 | SC-5 |
| CompliancePrivacyByDesign | 8900-8949 | 51500-51549 | SC-5 |
| ComplianceNIS2 | 9200-9299 | 51750-51849 | SC-6 |
| ComplianceCrossBorderTransfer | 9300-9399 | 51850-51949 | SC-6 |
| ComplianceProcessorAgreements | 9400-9499 | 52000-52099 | SC-6 |
| ComplianceAIAct | 9500-9599 | 52100-52199 | SC-6 |
| ComplianceAttestation | 9600-9699 | 52200-52299 | SC-6 |
| AspNetCore | 200-249 | 60000-60049 | OP-1 |
| OpenTelemetry | 7000-7099 | 60250-60349 | OP-1 |
| Polly | 3900-3949 | 60050-60099 | OP-2 |
| ExtensionsResilience | 3950-3999 | 60100-60149 | OP-2 |
| Hangfire | 4000-4049 | 60150-60199 | OP-2 |
| Quartz | 4050-4099 | 60200-60249 | OP-2 |
| Testing | 250-299 | 70000-70049 | TT-CI |
| Refit | 4650-4699 | 80000-80049 | TT-CI |
| AwsLambda | 4700-4749 | 80050-80099 | TT-CI |
| AzureFunctions | 4750-4799 | 80100-80149 | TT-CI |

## Blocks

Every block a plan reserved. Blocks below 10000 were recorded before the 10000+ zone existed and keep their status `reserved-pre-zone`; blocks recorded from now on are born in the zone. Rows are sorted by block. The Owner column holds the plan family, the ids it uses and the date of the assignment. The target extents Core and messaging 10000-12199, Database 20000-20649, Caching 30000-30349, Transports 40000-40549, Security and compliance 50000-52349, Observability and platform 60000-60349, Testing and tooling 70000-70049, Cloud and integration 80000-80149 are reserved by #4007 until its Z sub-issue closes the historical zone, so new blocks go after them.

| Block | Area | Owner | Status |
| --- | --- | --- | --- |
| 300-349 | Caching | wave 3 (plan-batch-2): cache-security-invalidation Note: assigned 2026-11-15 (300-1099 free per AGENTS.md section 7) | reserved-pre-zone |
| 350-399 | Caching | wave 3 (plan-batch-2): cache-stores-1 Note: assigned | reserved-pre-zone |
| 400-449 | Caching | wave 3 (plan-batch-2): cache-stores-2 Note: assigned | reserved-pre-zone |
| 450-499 | Caching | wave 3 (plan-batch-2): cache-patterns-1 Note: assigned | reserved-pre-zone |
| 500-549 | Caching | wave 3 (plan-batch-2): cache-patterns-2 Note: assigned | reserved-pre-zone |
| 550-599 | Security and compliance | wave 3 (plan-batch-2): validation-1 Note: assigned | reserved-pre-zone |
| 600-649 | Security and compliance | wave 3 (plan-batch-2): validation-2 Note: assigned | reserved-pre-zone |
| 650-699 | Security and compliance | wave 3 (plan-batch-2): validation-3 Note: assigned | reserved-pre-zone |
| 700-749 | Observability and platform | wave 3 (plan-batch-2): guards-1 Note: assigned | reserved-pre-zone |
| 750-799 | Observability and platform | wave 3 (plan-batch-2): guards-2 Note: assigned | reserved-pre-zone |
| 800-849 | Observability and platform | wave 3 (plan-batch-2): aspire-1 Note: assigned | reserved-pre-zone |
| 850-899 | Observability and platform | wave 3 (plan-batch-2): aspire-2 Note: assigned | reserved-pre-zone |
| 900-949 | Observability and platform | wave 3 (plan-batch-2): resilience-patterns-1 Note: assigned | reserved-pre-zone |
| 950-999 | Observability and platform | wave 3 (plan-batch-2): resilience-patterns-2 Note: assigned | reserved-pre-zone |
| 1000-1049 | Observability and platform | wave 3 (plan-batch-2): resilience-otel-misc Note: assigned | reserved-pre-zone |
| 1050-1099 | Transports | wave 3 (plan-batch-2): transport-new-1 Note: assigned | reserved-pre-zone |
| 5500-5799 | Security and compliance | platform-spec002 (#1234 5500-5549, #1235 5550-5699, #1236 5700-5749, #1238 5750-5799) Note: proposed in PRs #3503-#3506 | reserved-pre-zone |
| 5800-5849 | Core and messaging | msg-idempotency-saga-inbox (#3440 5800-5804, #1220 5805-5810, #1221 5811-5816, #2385 5817-5822; 5823-5849 free) Note: assigned 2026-11-11; packing fixed 2026-11-12 | reserved-pre-zone |
| 5850-5899 | Core and messaging | saga-state-machine (#297 StateMachine 5850-5874, MessagingStateMachineSagas 5875-5899; rest of the family inside these) Note: assigned 2026-11-11 | reserved-pre-zone |
| 5900-5949 | Security and compliance | compliance-consent: ComplianceDSRExtensions (#1195 5900-5905, #2700 5906-5913) Note: assigned 2026-11-11 (was 9800-9849, which collided with NIS2) | reserved-pre-zone |
| 5950-5969 | Security and compliance | ComplianceAIActGPAI (#845 ids 5950-5957; no ids left in ComplianceAIAct; the assembly Encina.Compliance.AIAct maps to both ranges; name is misleading for core tenant logs, rename to ComplianceAIActTenancy proposed in the #845 plan) Note: assigned 2026-11-11; plan fixed and armed 2026-11-12 | reserved-pre-zone |
| 6000-6249 | Security and compliance | claim-check family: MessagingClaimCheck 6000-6049 (#599 6000-6024, #122 6025-6049), StorageCore 6050-6099 and StorageProviders 6100-6149 (#1239), ClaimCheckProviders 6150-6199 (#122), SecurityColumnEncryption 6200-6249 (#1250) Note: assigned 2026-11-11 (was 5500-5749, which collided with platform-spec002) | reserved-pre-zone |
| 6250-6299 | Caching | lock family: DistributedLock assembly (#741 6250-6269, #717 6270-6299) Note: assigned 2026-11-11 (was 5500-5549, collided with platform-spec002) | reserved-pre-zone |
| 6300-6349 | Core and messaging | lock family: Encina.Http (#1233) Note: assigned 2026-11-11 (was 5600-5649, collided with platform-spec002) | reserved-pre-zone |
| 6350-6359 | Security and compliance | ComplianceDPIALock (#763: 6350 skipped, 6351 lock-provider presence) Note: proposed in PR #3534 | reserved-pre-zone |
| 6360-6369 | Security and compliance | AuditMartenErasure (new range, Encina.Audit.Marten): #2847 recorder 6360-6364 Note: claimed 2026-11-12 (AuditMarten 11300-11349 (formerly 2550-2599) is full) | reserved-pre-zone |
| 6370-6379 | Security and compliance | TenancyConfigurationAudit (new range): #752 ids 6370-6374 Note: claimed 2026-11-14; also #752 Security.Audit 50216-50218, #798 50213-50215 and 7400-7402, #1257 7420-7424 | reserved-pre-zone |
| 6400-6549 | Security and compliance | compliance-omnibus: ComplianceDPIACriteria 6400-6429 (#816), ComplianceENISA 6430-6449 (#1942), ComplianceEHDS 6450-6549 (#808) Note: assigned 2026-11-11 (was 9800-9959, collided with NIS2) | reserved-pre-zone |
| 6550-6599 | Security and compliance | wave 2: compliance-dsr-audit (family 13) Note: assigned 2026-11-11 | reserved-pre-zone |
| 6600-6649 | Security and compliance | wave 2: compliance-rules (14) Note: assigned | reserved-pre-zone |
| 6650-6699 | Core and messaging | wave 2: msg-dead-letter-ops (16) Note: assigned | reserved-pre-zone |
| 6700-6749 | Core and messaging | wave 2: msg-priority-partition (17) Note: assigned | reserved-pre-zone |
| 6750-6799 | Core and messaging | wave 2: scheduling-1 (18) Note: assigned | reserved-pre-zone |
| 6800-6849 | Core and messaging | wave 2: deadletter-retry-stores (19) Note: assigned | reserved-pre-zone |
| 6850-6899 | Observability and platform | wave 2: aspnet-api-3 (21) Note: assigned | reserved-pre-zone |
| 6900-6949 | Security and compliance | wave 2: audit-stores-2 (22) Note: assigned | reserved-pre-zone |
| 6950-6999 | Caching | wave 2: cache-providers-keys (23) Note: assigned | reserved-pre-zone |
| 7100-7149 | Core and messaging | wave 2: cdc-1 (24) Note: assigned | reserved-pre-zone |
| 7150-7199 | Observability and platform | wave 2: cli-1 (25) Note: assigned | reserved-pre-zone |
| 7200-7249 | Core and messaging | wave 2: es-integrity-crypto (27) Note: assigned | reserved-pre-zone |
| 7250-7299 | Core and messaging | wave 2: es-snapshots-projections (28) Note: assigned | reserved-pre-zone |
| 7300-7349 | Observability and platform | wave 2: feature-flags (29) Note: assigned | reserved-pre-zone |
| 7350-7399 | Observability and platform | wave 2: health-checks-1 (30) Note: assigned | reserved-pre-zone |
| 7400-7419 | Core and messaging | multitenancy-3: ABAC tenancy (#798) Note: assigned 2026-11-11 | reserved-pre-zone |
| 7420-7469 | Core and messaging | multitenancy-3: TenantIsolation (#1257) Note: assigned 2026-11-11 | reserved-pre-zone |
| 7500-7549 | Caching | wave 3: lock-messaging-integration (31): MessagingLocking 7500-7539 (#713 7500-7503, #714 7504, #715 7505, 7506-7539 free), MachineIdLease 7540-7549 (#2394 7540-7546) Note: assigned 2026-11-15; plans written locally (branches docs/plan-713/714/715/716/2394 in worktree pg-a, not pushed) | reserved-pre-zone |
| 7550-7599 | Caching | wave 3: lock-providers-1 (32): DistributedLockPostgreSQL 7550-7559 (#207 uses 7550-7557), DistributedLockMySQL 7560-7569, DistributedLockAzureBlob 7570-7579, DistributedLockDynamoDB 7580-7589, 7590-7599 spare; #609 MongoDB uses 20340-20348 inside the existing MongoDB range 20250-20349 (20349 spare; 20317-20339 left to the #594/#590 plans; formerly 3190-3198 inside 3100-3199) Note: assigned 2026-11-15; plans written locally (pg-a) | reserved-pre-zone |
| 7600-7649 | Core and messaging | wave 3: modules-1 (34) Note: assigned 2026-11-15 | reserved-pre-zone |
| 7650-7699 | Core and messaging | wave 3: modules-2 (35) Note: assigned 2026-11-15 | reserved-pre-zone |
| 7700-7749 | Core and messaging | wave 3: modules-3 (36): #761 7700-7702, #2442 7710-7712, #753 7720-7725; #3445 uses Refit 4657-4659 Note: plans written 2026-11-17 | reserved-pre-zone |
| 7750-7799 | Core and messaging | wave 3: msg-batching (37): Batching 7750-7779 (#302 7750-7757, #349 7758-7765, #339 7766-7769, 7770-7779 spare); 7780-7799 free Note: plans written 2026-11-17 | reserved-pre-zone |
| 7800-7849 | Caching | wave 3: msg-idempotency-pipeline (38): CachingIdempotency 7800-7819 (#334 7800-7803), 7820-7829 unused, MessagingNotificationIdempotency 7830-7839 (#733 7830-7835), MessagingScheduledIdempotency 7840-7849 (#735 7840-7842) Note: plans written 2026-11-17 | reserved-pre-zone |
| 7850-7899 | Core and messaging | wave 3: multitenancy-1 (39): TenancyPipeline 7850-7879 (#346 7850-7852, #338 7853-7854, #304 7855-7856), MessagingTenancy 7880-7899 (#125 7880-7882) Note: plans written 2026-11-17 | reserved-pre-zone |
| 7900-7949 | Core and messaging | wave 3: multitenancy-2 (40) Note: assigned 2026-11-15 | reserved-pre-zone |
| 9700-9749 | Security and compliance | #812 incident reporting Note: existing claim (from the #812 plan) | reserved-pre-zone |
| 9750-9799 | Transports | wave 3 (plan-batch-2): transport-new-2 Note: assigned Conflict: 9750-9799 is registered as SecurityBreakTheGlass; the plan must take a block in the 10000+ zone. | superseded |
| 9800-9899 | Security and compliance | compliance-nis2-1 (#822 owns the range) Note: proposed in PR #3509 | reserved-pre-zone |
| 9900-9949 | Security and compliance | wave 3 (plan-batch-2): audit-stores-1 Note: assigned | reserved-pre-zone |
| 10000-10099 | Core and messaging | #4007 Core (CM-1) | registered |
| 10100-10199 | Core and messaging | #4007 DomainModelingRepository (CM-2) | registered |
| 10200-10299 | Core and messaging | #4007 DomainModelingUnitOfWork (CM-2) | registered |
| 10300-10399 | Core and messaging | #4007 DomainModelingBulkOperations (CM-2) | registered |
| 10400-10499 | Core and messaging | #4007 DomainModelingSpecification (CM-2) | registered |
| 10500-10599 | Core and messaging | #4007 DomainModelingAudit (CM-2) | registered |
| 10600-10699 | Core and messaging | #4007 Tenancy (CM-2) | registered |
| 10700-10799 | Core and messaging | #4007 ModuleIsolation (CM-3) | registered |
| 10800-10899 | Core and messaging | #4007 MessagingOutbox (CM-3) | registered |
| 10900-10999 | Core and messaging | #4007 MessagingInbox (CM-3) | registered |
| 11000-11099 | Core and messaging | #4007 MessagingSaga (CM-3) | registered |
| 11100-11199 | Core and messaging | #4007 MessagingScheduling (CM-3) | registered |
| 11200-11249 | Core and messaging | #4007 MessagingEncryption (CM-5) | registered |
| 11250-11299 | Core and messaging | #4007 DomainModelingDomainEvents (CM-2) | registered |
| 11300-11349 | Core and messaging | #4007 AuditMarten (CM-6) | registered |
| 11350-11549 | Core and messaging | #4007 Marten (CM-6) | registered |
| 11550-11749 | Core and messaging | #4007 Messaging (CM-4) | registered |
| 11750-11799 | Core and messaging | #4007 TenancyAspNetCore (CM-2) | registered |
| 11800-11899 | Core and messaging | #4007 Cdc (CM-5) | registered |
| 11900-11949 | Core and messaging | #4007 CdcSqlServer (CM-5) | registered |
| 11950-11999 | Core and messaging | #4007 CdcDebezium (CM-5) | registered |
| 12000-12049 | Core and messaging | #4007 CdcMySql (CM-5) | registered |
| 12050-12099 | Core and messaging | #4007 MessagingRecoverability (CM-4) | registered |
| 12100-12199 | Core and messaging | #4007 IdGeneration (CM-3) | registered |
| 20000-20099 | Database | #4007 EntityFrameworkCoreSoftDelete (DB-1) | registered |
| 20100-20149 | Database | #4007 EntityFrameworkCoreQueryCache (DB-1) | registered |
| 20150-20249 | Database | #4007 EntityFrameworkCore (DB-1) | registered |
| 20250-20349 | Database | #4007 MongoDB (DB-2) | registered |
| 20350-20399 | Database | #4007 ADOSqlServer (DB-2) | registered |
| 20400-20449 | Database | #4007 ADOPostgreSQL (DB-2) | registered |
| 20450-20499 | Database | #4007 ADOMySQL (DB-2) | registered |
| 20500-20549 | Database | #4007 DapperSqlServer (DB-2) | registered |
| 20550-20599 | Database | #4007 DapperPostgreSQL (DB-2) | registered |
| 20600-20649 | Database | #4007 DapperMySQL (DB-2) | registered |
| 30000-30049 | Caching | #4007 Caching (CA-1) | registered |
| 30050-30099 | Caching | #4007 CachingMemory (CA-1) | registered |
| 30100-30149 | Caching | #4007 CachingRedis (CA-1) | registered |
| 30150-30199 | Caching | #4007 CachingHybrid (CA-1) | registered |
| 30200-30249 | Caching | #4007 DistributedLockInMemory (CA-2) | registered |
| 30250-30299 | Caching | #4007 DistributedLockRedis (CA-2) | registered |
| 30300-30349 | Caching | #4007 DistributedLockSqlServer (CA-2) | registered |
| 40000-40049 | Transports | #4007 RabbitMQ (TR-1) | registered |
| 40050-40099 | Transports | #4007 Kafka (TR-1) | registered |
| 40100-40149 | Transports | #4007 NATS (TR-1) | registered |
| 40150-40199 | Transports | #4007 MQTT (TR-1) | registered |
| 40200-40249 | Transports | #4007 AzureServiceBus (TR-1) | registered |
| 40250-40299 | Transports | #4007 AmazonSQS (TR-1) | registered |
| 40300-40349 | Transports | #4007 RedisPubSub (TR-2) | registered |
| 40350-40399 | Transports | #4007 InMemory (TR-2) | registered |
| 40400-40449 | Transports | #4007 GRpc (TR-2) | registered |
| 40450-40499 | Transports | #4007 GraphQL (TR-2) | registered |
| 40500-40549 | Transports | #4007 SignalR (TR-2) | registered |
| 50000-50099 | Security and compliance | #4007 Sanitization (SC-1) | registered |
| 50100-50199 | Security and compliance | #4007 SecurityAuditRead (SC-1) | registered |
| 50200-50299 | Security and compliance | #4007 SecurityAudit (SC-1) | registered |
| 50300-50399 | Security and compliance | #4007 SecuritySecrets (SC-2) | registered |
| 50400-50449 | Security and compliance | #4007 SecuritySecretsAzureKeyVault (SC-2) | registered |
| 50450-50499 | Security and compliance | #4007 SecuritySecretsAwsSecretsManager (SC-2) | registered |
| 50500-50549 | Security and compliance | #4007 SecuritySecretsHashiCorpVault (SC-2) | registered |
| 50550-50599 | Security and compliance | #4007 SecuritySecretsGoogleCloudSecretManager (SC-2) | registered |
| 50600-50649 | Security and compliance | #4007 Security (SC-1) | registered |
| 50650-50699 | Security and compliance | #4007 SecurityPII (SC-1) | reserved |
| 50700-50799 | Security and compliance | #4007 ComplianceGDPR (SC-4) | reserved |
| 50800-50899 | Security and compliance | #4007 ComplianceConsent (SC-4) | reserved |
| 50900-50949 | Security and compliance | #4007 ComplianceDSR (SC-4) | reserved |
| 50950-50999 | Security and compliance | #4007 ComplianceLawfulBasis (SC-4) | reserved |
| 51000-51049 | Security and compliance | #4007 ComplianceAnonymization (SC-4) | reserved |
| 51050-51099 | Security and compliance | #4007 MartenGDPRCryptoShredding (SC-4) | reserved |
| 51100-51199 | Security and compliance | #4007 ComplianceRetention (SC-5) | reserved |
| 51200-51299 | Security and compliance | #4007 ComplianceDataResidency (SC-5) | reserved |
| 51300-51399 | Security and compliance | #4007 ComplianceBreachNotification (SC-5) | reserved |
| 51400-51499 | Security and compliance | #4007 ComplianceDPIA (SC-5) | reserved |
| 51500-51549 | Security and compliance | #4007 CompliancePrivacyByDesign (SC-5) | reserved |
| 51550-51649 | Security and compliance | #4007 SecurityABAC (SC-3) | registered |
| 51650-51749 | Security and compliance | #4007 SecurityAntiTampering (SC-3) | registered |
| 51750-51849 | Security and compliance | #4007 ComplianceNIS2 (SC-6) | reserved |
| 51850-51949 | Security and compliance | #4007 ComplianceCrossBorderTransfer (SC-6) | reserved |
| 52000-52099 | Security and compliance | #4007 ComplianceProcessorAgreements (SC-6) | reserved |
| 52100-52199 | Security and compliance | #4007 ComplianceAIAct (SC-6) | reserved |
| 52200-52299 | Security and compliance | #4007 ComplianceAttestation (SC-6) | reserved |
| 52300-52349 | Security and compliance | #4007 SecurityBreakTheGlass (SC-3) | registered |
| 60000-60049 | Observability and platform | #4007 AspNetCore (OP-1) | reserved |
| 60050-60099 | Observability and platform | #4007 Polly (OP-2) | reserved |
| 60100-60149 | Observability and platform | #4007 ExtensionsResilience (OP-2) | reserved |
| 60150-60199 | Observability and platform | #4007 Hangfire (OP-2) | reserved |
| 60200-60249 | Observability and platform | #4007 Quartz (OP-2) | reserved |
| 60250-60349 | Observability and platform | #4007 OpenTelemetry (OP-1) | reserved |
| 70000-70049 | Testing and tooling | #4007 Testing (TT-CI) | reserved |
| 80000-80049 | Cloud and integration | #4007 Refit (TT-CI) | reserved |
| 80050-80099 | Cloud and integration | #4007 AwsLambda (TT-CI) | reserved |
| 80100-80149 | Cloud and integration | #4007 AzureFunctions (TT-CI) | reserved |

### Status vocabulary

| Status | Meaning |
| --- | --- |
| registered | An `EventIdRanges.cs` range with the same bounds exists. |
| reserved | A block in the 10000+ zone that a plan holds and code has not registered yet. |
| reserved-pre-zone | A block below 10000 recorded before the zone existed; the allow-list for the rule that nothing else may lie below 10000. |
| superseded | Kept for history and ignored by the checks. 9750-9799 conflicts with the registered `SecurityBreakTheGlass` range, so its plan must take a 10000+ block. |
| free | Ignored by the checks. |

Block 7900-7949 (multitenancy-2) is unused and therefore free again as of 2026-11-18; its row is kept until the migration (#4007) or a plan releases it.

## Ids inside existing package ranges

Plans claim single ids inside a range a package already owns. These claims are not blocks and are not parsed; check them before using an id.

| Range | Ids | Plan |
| --- | --- | --- |
| (existing ranges) | MessagingSaga 11006; Messaging 11721-11722 (verified free on main 2026-11-12) | #736 |
| AspNetCore 200-249 | 208-211 | #3443 |
| AspNetCore 200-249 | 212-217 | #710 |
| AspNetCore 200-249 | 218-225 | #2229 |
| Marten | 11451-11470 | #2383 (on main) |
| Marten | 11471-11480 | #2384 |
| Marten | 11481-11495 | #584 (if D2 keeps it in Encina.Marten) |
| Cdc 11800-11899 | 11854-11891 | #2393, #634, #635, #636 |
| Cdc 11800-11899 | 11892-11893 | #2343 (registered, on this branch) |
| Kafka | 40056-40075 | #587 |
| Security 50600-50649 | 50605-50607 | #204 |
| Security 50600-50649 | 50608 | #5418 |
| Tenancy | 10605-10610 | #711 |
| SecurityAuditRead | 50150-50155 | #1194 |
| AspNetCore 200-249 | 226-229 | #454 |
| AspNetCore 200-249 | 230-231 | #355 |
| ComplianceAIAct 9500-9599 | 9500-9512 core, 9513-9529 #847, 9530-9547 #842, 9548-9561 #838, 9562-9575 #840, 9576-9587 #841, 9588-9599 #843 (registered 2026-11-17 from the merged plans; #845 uses ComplianceAIActGPAI 5950-5969, not this range) | AI Act family (ADR 068) |
| Consent | #811 8269-8274, #1197 8275-8276, #810 8277-8280, #1199 8281-8289, #1255 8290-8295; 8296-8299 free | 2026-11-11 |
| ProcessorAgreements | 9486-9493 #1198 | |
| SecuritySecrets 50300-50399 | 50351-50370 | #1246 (tenant-aware secrets) |
| Marten | 11496 | #1118 |
| MartenGDPRCryptoShredding 8450-8499 | 8485-8488 | #2455 (merged plan) |
| MartenGDPRCryptoShredding 8450-8499 | 8489-8491 | #2457 (8491 only if the UserId warning is chosen) |
| AuditMarten 11300-11349 | 11343-11348 | #3049 (merged plan); 11349 free |
| AuditMartenSubjectErasure (new, inside the 7200-7249 es-integrity-crypto block) | range 7200-7224, ids 7200-7207 used | #2903 |
| SecurityAuditRead 50150-50155 | only 50150-50151 used | #1194 |
| (new range) ComplianceNIS2Governance 7470-7499 | #827 (NIS2 sibling of #822); the #827 plan registers the range and uses ids from 7470 up | assigned 2026-11-13 |
| DPIA | 8897-8899 already used by DPIALogMessages, so the #1243 plan reservation is stale; 8848-8849 free | |
| ComplianceBreachNotification 8700-8799 | 8792-8793 and 8797 used by #4301 (PR #5353), 8794-8796 used by #5414 (PR #5508), 8798-8799 free | the reservations of the #813 plan (8792-8794) and the #1964 plan (8795-8799) are stale, tracked in #5511 |
| LawfulBasis | 8387-8390 #815 | |
| MessagingScheduling 11100-11199 | 11126-11189 (#1222, #146, #150, #133, #147) | |
| FeatureFlags (new, #604) | 7300-7349: #604 owns the range; #300 7306-7309, #345 7310-7315, #451 7330-7339, #607 ServiceDiscovery 7340-7349 | |
| Family blocks used | 6900-6949 (#582 6900-6914, #585 6925-6934, #586 6935-6949); 6950-6979 #277; 7100-7119 #633; 7250-7299 es-snapshots (#320, #323, #324, #326, #535); 6650-6689 (#135, #2013); 6550-6599 (#1248, #1242, #1240, #1241) | |

### msg-batching claims inside existing ranges (2026-11-17)

| Range | Ids | Plan |
| --- | --- | --- |
| Messaging | 11723-11726 | #121 |
| Kafka | 40076-40077 | #252 |
| AzureServiceBus | 40212-40214 | #252 |
| RabbitMQ | 40006-40008 | #252 |
| NATS | 40110-40112 | #252 |
| MQTT | 40156-40158 | #252 |
| RedisPubSub | 40306-40308 | #252 |
| InMemory | 40360-40362 | #252 |
| SQS | 40256-40259 (reused) | #252 |

### multitenancy-2 claims inside existing ranges (2026-11-18)

| Range | Ids | Plan |
| --- | --- | --- |
| Messaging outbox | 10807-10809 | #737 |
| Messaging inbox | 10913-10915 | #760 |
| Polly | 3922-3924 | #740 |

### observability-core-1 / misc-startup claims inside existing ranges (2026-11-18)

| Range | Ids | Plan |
| --- | --- | --- |
| Core | 10077-10083 | #2382 |
| Core | 10084-10085 | #132 |
| Core | 10091 | #4928 |
| Messaging | 11727-11729 (reserved if planned) | #176 |

### Plan claims inside existing ranges and blocks (2026-11-27)

| Range | Ids | Plan |
| --- | --- | --- |
| Marten | 11497 | #764 (merged plan); option B of the pending Dilemma in the #697 plan (Marten 11497-11502) would collide with 11497 if chosen |
| SecurityAudit 50200-50299 | 50219-50223 | #4384 (merged plan) |
| CachingPatterns (block 450-499, cache-patterns-1) | 488-489 | #4396 |
| CachingPatterns (block 450-499, cache-patterns-1) | 490-493 | #4398 |
| CachingPatterns (block 450-499, cache-patterns-1) | 494-495 | #4397 |
| cache-patterns-2 block 500-549 | 520-523 | #4411 |
| cache-patterns-2 block 500-549 | 524-525 | #4412 |
| cache-patterns-2 block 500-549 | 526-527 | #4413 |
| cache-patterns-2 block 500-549 | 528-533 | #4414 (#4416 reuses 528 and 60351) |
| cache-patterns-2 block 500-549 | 534-537 | #4415 |
| cache-patterns-2 block 500-549 | 538-541 | #4417; 542-549 free |
| ResilienceLoadShedding 912-923 | 917-919 | #4395 |
| ResilienceProvider 970-984 (#742 range) | 976-980 | #4392 |
| Resilience timeouts block 950-999 | 955-957 | #4391 |
| Polly 3900-3949 | 3925-3930 | #4380 (the #3976 plan also claims 3925-3927; the owner is settled in #4548) |

## ADR numbers

Plans name an ADR number only from this table; otherwise they write "ADR number assigned when the ADR pull request opens". Existing: 063 is the last merged; 059 and 061 are reserved in [the ADR index](../architecture/adr/index.md).

| ADR | Owner |
| --- | --- |
| 062 | #3419 error category contract (sub-issue S1) |
| 064 | NIS2 family (#822 plan) |
| 065 | claim check (#122 plan) |
| 066 | column encryption (#1250 plan) |
| 067 | Encina.Storage (#1239 plan) |
| 068 | AI Act family (#838 plan) |

## History: the exhaustion decision (2026-11-18)

On 2026-11-18 the maintainer chose option D for the exhaustion of the 1-9999 space: a 10000+ zone with one base per area. This decision is superseded by the "Amendment (2026-11-20, #4006): the 10000+ zone" of [ADR-021](../architecture/adr/021-eventid-uniqueness-enforcement.md), which holds the zone rule. Blocks already reserved below 10000 are not rewritten; their migration is issue #4007.
