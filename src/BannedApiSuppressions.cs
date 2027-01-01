// Baseline of the banned clock reads (RS0030, #3482; AGENTS.md section 3). It may only shrink.
//
// Directory.Build.props compiles this one file into every src project. An entry whose target is not in
// the project being compiled is ignored, so one list serves them all. Each entry covers one member that
// read DateTime/DateTimeOffset.UtcNow when the gate was added.
//
// Do NOT add entries: new code takes an injected TimeProvider. When you fix a member, delete its entry
// (a left-over entry does not break the build, so review has to catch it). An entry covers its whole
// member, so a second read added to a listed member is not flagged either.

using System.Diagnostics.CodeAnalysis;

// Encina
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Sharding.Migrations.ShardedMigrationCoordinator.ApplyToAllShardsAsync(Encina.Sharding.Migrations.MigrationScript,Encina.Sharding.Migrations.MigrationOptions,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Sharding.Migrations.ShardedMigrationCoordinator.DetectDriftAsync(Encina.Sharding.Migrations.DriftDetectionOptions,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Sharding.Migrations.ShardedMigrationCoordinator.CompareWithBaselineAsync(System.Collections.Generic.IReadOnlyList{Encina.Sharding.ShardInfo},Encina.Sharding.ShardInfo,System.Boolean,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Sharding.ReferenceTables.PollingRefreshDetector.ReplicateIfChangedAsync(Encina.Sharding.ReferenceTables.ReferenceTableConfiguration,System.String,System.Diagnostics.Activity,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Sharding.ReferenceTables.ReferenceTableReplicationService.PollDueTablesAsync(System.Collections.Generic.List{Encina.Sharding.ReferenceTables.ReferenceTableConfiguration},System.Collections.Generic.Dictionary{System.Type,System.DateTime},System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Sharding.Shadow.ShadowShardRouterDecorator.CompareAsync(System.String,System.Threading.CancellationToken)")]

// Encina.ADO.MySQL
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.ADO.MySQL.Sharding.Migrations.AdoMigrationHistoryStore.RecordAppliedAsync(System.String,Encina.Sharding.Migrations.MigrationScript,System.TimeSpan,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.ADO.MySQL.Sharding.Migrations.AdoMigrationHistoryStore.RecordRolledBackAsync(System.String,System.String,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.ADO.MySQL.Sharding.Migrations.AdoMigrationHistoryStore.ApplyHistoricalMigrationsAsync(System.String,System.Collections.Generic.IReadOnlyList{Encina.Sharding.Migrations.MigrationScript},System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.ADO.MySQL.Sharding.Migrations.MySqlSchemaIntrospector.ReadSchemaAsync(System.String,System.Data.IDbConnection,System.Boolean,System.Threading.CancellationToken)")]

// Encina.ADO.SqlServer
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.ADO.SqlServer.Sharding.Migrations.AdoMigrationHistoryStore.RecordAppliedAsync(System.String,Encina.Sharding.Migrations.MigrationScript,System.TimeSpan,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.ADO.SqlServer.Sharding.Migrations.AdoMigrationHistoryStore.RecordRolledBackAsync(System.String,System.String,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.ADO.SqlServer.Sharding.Migrations.AdoMigrationHistoryStore.ApplyHistoricalMigrationsAsync(System.String,System.Collections.Generic.IReadOnlyList{Encina.Sharding.Migrations.MigrationScript},System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.ADO.SqlServer.Sharding.Migrations.SqlServerSchemaIntrospector.ReadSchemaAsync(System.String,System.Data.IDbConnection,System.Boolean,System.Threading.CancellationToken)")]

// Encina.Compliance.Anonymization
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.Anonymization.Model.AnonymizationAuditEntry.Create(Encina.Compliance.Anonymization.Model.AnonymizationOperation,System.Nullable{Encina.Compliance.Anonymization.Model.AnonymizationTechnique},System.String,System.String,System.String,System.String)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.Anonymization.Model.AnonymizationProfile.Create(System.String,System.Collections.Generic.IReadOnlyList{Encina.Compliance.Anonymization.Model.FieldAnonymizationRule},System.String)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.Anonymization.Model.TokenMapping.Create(System.String,System.String,System.Byte[],System.String,System.Nullable{System.DateTimeOffset})")]

// Encina.Compliance.Attestation
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.Attestation.Health.AttestationHealthCheck.CheckHealthAsync(Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckContext,System.Threading.CancellationToken)")]

// Encina.Compliance.BreachNotification
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.BreachNotification.Detection.Rules.AnomalousQueryPatternRule.EvaluateAsync(Encina.Compliance.BreachNotification.Model.SecurityEvent,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.BreachNotification.Detection.Rules.MassDataExfiltrationRule.EvaluateAsync(Encina.Compliance.BreachNotification.Model.SecurityEvent,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.BreachNotification.Detection.Rules.PrivilegeEscalationRule.EvaluateAsync(Encina.Compliance.BreachNotification.Model.SecurityEvent,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.BreachNotification.Detection.Rules.UnauthorizedAccessRule.EvaluateAsync(Encina.Compliance.BreachNotification.Model.SecurityEvent,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.BreachNotification.Model.BreachAuditEntry.Create(System.String,System.String,System.String,System.String)")]

// Encina.Compliance.CrossBorderTransfer
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.CrossBorderTransfer.Aggregates.ApprovedTransferAggregate.Apply(System.Object)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.CrossBorderTransfer.Aggregates.SCCAgreementAggregate.Apply(System.Object)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.CrossBorderTransfer.Aggregates.TIAAggregate.Apply(System.Object)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.CrossBorderTransfer.Services.DefaultTIAService.ProjectToReadModel(Encina.Compliance.CrossBorderTransfer.Aggregates.TIAAggregate)")]

// Encina.Compliance.DataSubjectRights
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.DataSubjectRights.CsvExportFormatWriter.WriteAsync(System.Collections.Generic.IReadOnlyList{Encina.Compliance.DataSubjectRights.PersonalDataLocation},System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.DataSubjectRights.JsonExportFormatWriter.WriteAsync(System.Collections.Generic.IReadOnlyList{Encina.Compliance.DataSubjectRights.PersonalDataLocation},System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.DataSubjectRights.XmlExportFormatWriter.WriteAsync(System.Collections.Generic.IReadOnlyList{Encina.Compliance.DataSubjectRights.PersonalDataLocation},System.Threading.CancellationToken)")]

// Encina.Compliance.NIS2
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Compliance.NIS2.NIS2CompliancePipelineBehavior`2.BuildAuditEntry(Encina.IRequestContext,System.String,System.Collections.Generic.List{System.String},System.Collections.Generic.List{System.String},System.String)")]

// Encina.EntityFrameworkCore
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.EntityFrameworkCore.Sharding.Migrations.EfCoreMigrationHistoryStore`1.RecordAppliedAsync(System.String,Encina.Sharding.Migrations.MigrationScript,System.TimeSpan,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.EntityFrameworkCore.Sharding.Migrations.EfCoreMigrationHistoryStore`1.RecordRolledBackAsync(System.String,System.String,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.EntityFrameworkCore.Sharding.Migrations.EfCoreMigrationHistoryStore`1.ApplyHistoricalMigrationsAsync(System.String,System.Collections.Generic.IReadOnlyList{Encina.Sharding.Migrations.MigrationScript},System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.EntityFrameworkCore.Sharding.Migrations.EfCoreSchemaIntrospector`1.IntrospectFromModel(Encina.Sharding.ShardInfo)")]

// Encina.IdGeneration
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.IdGeneration.UlidId.NewUlid")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.IdGeneration.UuidV7Id.NewUuidV7")]

// Encina.Messaging
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Messaging.Health.ReferenceTableHealthCheck.CheckHealthCoreAsync(System.Threading.CancellationToken)")]

// Encina.MongoDB
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.MongoDB.Sharding.Migrations.MongoMigrationHistoryStore.RecordAppliedAsync(System.String,Encina.Sharding.Migrations.MigrationScript,System.TimeSpan,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.MongoDB.Sharding.Migrations.MongoMigrationHistoryStore.RecordRolledBackAsync(System.String,System.String,System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.MongoDB.Sharding.Migrations.MongoMigrationHistoryStore.ApplyHistoricalMigrationsAsync(System.String,System.Collections.Generic.IReadOnlyList{Encina.Sharding.Migrations.MigrationScript},System.Threading.CancellationToken)")]
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.MongoDB.Sharding.Migrations.MongoSchemaIntrospector.IntrospectAsync(Encina.Sharding.ShardInfo,System.Boolean,System.Threading.CancellationToken)")]

// Encina.Security.Secrets
[assembly: SuppressMessage("ApiDesign", "RS0030", Scope = "member", Target = "~M:Encina.Security.Secrets.Caching.CachingSecretWriterDecorator.PublishInvalidationAsync(System.String,System.String,System.Threading.CancellationToken)")]
