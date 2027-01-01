---
title: "How to work with the provider parity matrix test"
layout: default
nav_exclude: true
---

# How to work with the provider parity matrix test

This guide is for contributors who add or change a store, a repository or a database provider package, or who see the provider parity test fail. It shows how to read the failure, how to list or close a gap, how to extend the catalog and how to prove the test can fail. The test comes from issue [#5167](https://github.com/dlrivada/Encina/issues/5167) and enforces the database rule of [AGENTS.md section 5](../../AGENTS.md): every provider-dependent feature exists in all the database providers.

## What the test checks

For each interface of the catalog and each of the eight provider packages, the test asks three questions. The EF Core package counts once for its three databases.

| Kind | Question | How it is answered |
| --- | --- | --- |
| `implementation` | Does a non-abstract class in the package implement the interface? | Reflection over the package assembly |
| `registration` | Does the package's registration leave a service descriptor for the interface? | The package's `AddEncina*` calls run with every opt-in flag on; each recipe (messaging, repository, unit of work, bulk operations, sharding) runs on its own `ServiceCollection`, and no connection is opened |
| `contract` | Is there a test class deriving the shared contract base of the store? | A scan of the source text of `tests/**/*.cs`, because the contract tests project cannot be reflected from the unit tests |

A separate test makes sure the catalog itself is complete: every public store interface must be in the catalog or excluded with a reason (see [Add an interface to the catalog](#add-an-interface-to-the-catalog)).

The check is structural only. Whether a store behaves correctly stays with the contract and integration tests.

Only a store whose catalog item names a contract base class can pass the `contract` check. A store registered with `null` as its base has no shared contract yet, so every provider reports a `contract` gap for it, and each such gap is listed in the gap file with its issue until the base exists.

A gap that exists must be listed in `provider-parity-gaps.json` with the open issue that tracks it. A listed gap that no longer exists also fails the test, so a fix has to delete its row.

The files are in `tests/Encina.UnitTests/Testing/Architecture/ProviderParity/`:

| File | Role |
| --- | --- |
| `ProviderParityCatalog.cs` | The providers, the interfaces (items), the registration recipes and the gap computation |
| `ProviderParityTests.cs` | Fails on an unlisted gap and on a stale row; guards the scan itself |
| `ProviderParityGapFileTests.cs` | Fails when a row of the gap file is malformed |
| `provider-parity-gaps.json` | The listed gaps |

## Run it

From the repository root:

```bash
dotnet test tests\Encina.UnitTests\Encina.UnitTests.csproj --filter "FullyQualifiedName~ProviderParity"
```

A failure names the cell as `<interface> / <provider> / <kind>` and says what to do: a new gap asks you to add the row or fix the provider, a stale row asks you to remove it.

## Fix a new gap or list it

1. Prefer fixing the provider: implement the interface, register it in the package's `AddEncina*` method, or add the contract test class that derives the shared base.
2. If the fix does not belong in the current work, open an issue for it (see the [issue rules](../../AGENTS.md)) and add a row to `provider-parity-gaps.json`.
3. When an issue is fixed, delete its row. The test tells you it is stale.

## The gap file row

An example row (shortened to two providers):

```json
{
  "store": "IBulkOperations",
  "providers": ["ADO.PostgreSQL", "ADO.MySQL"],
  "kind": "registration",
  "issue": 5032,
  "note": "These packages have no AddEncinaBulkOperations method."
}
```

| Field | Meaning |
| --- | --- |
| `store` | The `Name` of a catalog item, such as `IBulkOperations` |
| `providers` | Provider ids from the catalog: `ADO.SqlServer`, `ADO.PostgreSQL`, `ADO.MySQL`, `Dapper.SqlServer`, `Dapper.PostgreSQL`, `Dapper.MySQL`, `EFCore`, `MongoDB`. One row expands to one cell per provider |
| `kind` | `implementation`, `registration` or `contract` |
| `issue` | The number of the open issue that tracks the gap; required and greater than zero |
| `note` | Optional free text saying what is missing |

The gap file test rejects an unknown store, provider or kind, a missing issue, an empty provider list, a provider the interface does not apply to, a `contract` row for a non-store interface, an `implementation` row for an interface that is not checked for one, and a cell listed twice.

## Add an interface to the catalog

In `ProviderParityCatalog.Items` add a `ParityItem`. The `Store<T>` helper builds a messaging store that applies to every family, is checked for an implementation, is registered by the `messaging` recipe and takes an optional contract base class name:

```csharp
Store<IOutboxStore>("IOutboxStore", "OutboxStoreContract"),
```

For any other interface use the `ParityItem` constructor. Its parameters, in order, are: `Name` (used in the gap file), `Interface` (open when generic), `PerPackageInterfaceName`, `CheckImplementation`, `Families`, `Recipe`, `IsStore` and `ContractBase`. `IsStore` turns the `contract` kind on; `CheckImplementation` turns the `implementation` kind on. The recipe is one of `messaging`, `repository`, `unit-of-work`, `bulk` and `sharding`; the `bulk` recipe calls `AddEncinaBulkOperations` when the package has it. An interface that each package defines for itself, such as `IEntityMapping`, passes a null `Interface` and its metadata name as `PerPackageInterfaceName`, and is not checked for an implementation.

Then run the test. Every provider that lacks the new interface appears as a new gap: fix it or list it with its issue.

A new store interface does not have to be added by hand to be noticed. `EveryPublicStoreInterface_IsInTheCatalogOrExcludedWithAReason` reflects over every public `I*Store` interface in the assemblies the catalog interfaces come from. Each one must be in `ProviderParityCatalog.Items` or in `ProviderParityCatalog.ExcludedStores`, a dictionary from the interface name to a one-line reason:

```csharp
["IDelayedRetryStore"] = "No database provider package implements it; it is not part of the provider matrix.",
```

So adding a store interface to `Encina.Messaging` fails the test until someone adds a catalog item or an exclusion with a reason. A stale exclusion also fails: an entry for an interface that no longer exists, or one the catalog now covers, has to be removed.

`IAuditLogStore` is in the catalog and is registered by the `messaging` recipe because the recipe turns `UseAuditLogStore` on, like the other opt-in flags.

A contract base named in the catalog must be declared as `abstract class <Name>` under `tests/`; a test guards against a renamed or deleted base that would otherwise read as "every provider lacks it".

## Add a provider package

1. Add a `Provider(...)` entry to `ProviderParityCatalog.Providers` with the provider id, its family, the package assembly and one registration call for each recipe (messaging, repository, unit of work, sharding). The messaging call must turn every opt-in flag on.
2. Make sure the new test classes that derive a contract base name the provider in their folder or class name; the scan reads the provider from there.
3. Run the test and list or fix whatever it reports.

## Prove the test can fail

A check that has never failed is not proven. Try both directions by editing `provider-parity-gaps.json` (the test always reads the file in the repository):

- Delete a row from `provider-parity-gaps.json`, then run the command above. `EveryGap_IsListedInTheGapFile` fails and names the cell that is now unlisted.
- Add a row for a cell that is not a gap, for example a `registration` row for a provider that registers the interface. `EveryListedGap_StillExists` fails with "remove the row".

Restore the file afterwards with `git checkout -- tests/Encina.UnitTests/Testing/Architecture/ProviderParity/provider-parity-gaps.json`.

## Related

- [AGENTS.md section 5](../../AGENTS.md): the provider matrix and the rule this test enforces.
- [Testing guide](../en/guides/TESTING.md): the test projects and how they fit together.
- [Integration tests](integration-tests.md): the real-database behaviour the parity matrix does not cover.
- Issue [#5167](https://github.com/dlrivada/Encina/issues/5167): the origin of the matrix.
