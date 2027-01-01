---
title: "CDC: MySQL Provider"
layout: default
parent: "Features"
---

# CDC: MySQL Provider

MySQL CDC connector using **Binary Log (binlog) Replication** to capture row-level changes from MySQL databases. For the provider-independent concepts see [Change Data Capture](cdc.md).

## Overview

| Property | Value |
| --- | --- |
| **Package** | `Encina.Cdc.MySql` |
| **CDC Mechanism** | Binary Log Replication |
| **Position Type** | `MySqlCdcPosition` (GTID or file/position) |
| **Connector Class** | `MySqlCdcConnector` |
| **Extension Method** | `AddEncinaCdcMySql()` |

MySQL binlog replication captures row-level changes by reading the binary log. It supports both GTID-based and traditional file/position-based tracking.

## Prerequisites

### Supported MySQL versions

- MySQL 8.4 LTS and MySQL 9.x are supported.
- MySQL 8.0 is not supported: it is out of vendor support and has no `SHOW BINARY LOG STATUS` statement, which the connector runs to read the current binlog file and position.
- MySQL only; MariaDB is not supported.

Binary logging must be enabled when the server starts (`--log-bin`, or `log_bin` in the option file). It is on by default in MySQL 8.4 and later, and it cannot be switched on at runtime with `SET GLOBAL`.

The connector depends on the `MySqlCdc` package at version 5.0.0-preview2 until the first stable 5.x release (#2978), so that dependency is a preview.

### 1. Enable Row-Based Binary Logging

In `my.cnf` / `my.ini`:

```ini
[mysqld]
binlog_format = ROW         # Required (default in MySQL 8+)
binlog_row_image = FULL     # Recommended for before-values
server-id = 1               # Unique server ID
log_bin = mysql-bin          # Enable binary logging (on by default in 8.4 and later)
```

### 2. Grant Replication Privileges

```sql
CREATE USER 'cdc_user'@'%' IDENTIFIED BY 'password';
GRANT REPLICATION SLAVE, REPLICATION CLIENT ON *.* TO 'cdc_user'@'%';
GRANT SELECT ON mydb.* TO 'cdc_user'@'%';
FLUSH PRIVILEGES;
```

### 3. Verify Binary Logging

```sql
SHOW VARIABLES LIKE 'binlog_format';     -- Should be ROW
SHOW VARIABLES LIKE 'binlog_row_image';  -- Should be FULL
SHOW VARIABLES LIKE 'log_bin';           -- Should be ON
SHOW BINARY LOG STATUS;                   -- Shows current binlog file/position
```

## Installation

```bash
dotnet add package Encina.Cdc
dotnet add package Encina.Cdc.MySql
```

## Configuration

```csharp
services.AddEncinaCdc(config =>
{
    config.UseCdc()
          .AddHandler<Order, OrderChangeHandler>()
          .WithTableMapping<Order>("mydb.orders");
});

services.AddEncinaCdcMySql(opts =>
{
    opts.ConnectionString = "Server=mysql.internal.example.com;Database=mydb;User=cdc_user;Password=...;SslMode=VerifyFull";
    opts.Hostname = "mysql.internal.example.com";
    opts.Port = 3306;
    opts.Username = "cdc_user";
    opts.Password = "password";
    // Required, no default. See "Transport of the replication stream".
    opts.ReplicationTransportSecurity =
        MySqlCdcReplicationTransportSecurity.EncryptedWithoutCertificateValidation;
    opts.ServerId = 100;            // Must be unique per replication client
    opts.UseGtid = true;           // Recommended
    opts.IncludeDatabases = ["mydb"];
    opts.IncludeTables = ["mydb.orders", "mydb.customers"];
});
```

### MySqlCdcOptions

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ConnectionString` | `string` | `""` | MySQL connection string (reads the current binlog position). Required; every server in it is validated |
| `Hostname` | `string` | `"localhost"` | MySQL server hostname. The default is rejected unless `AllowLocalEndpoints` is `true` |
| `AllowLocalEndpoints` | `bool` | `false` | Allows `Hostname` and the connection string servers to target `localhost`, loopback or a local socket |
| `Port` | `int` | `3306` | MySQL server port |
| `Username` | `string` | `""` | Replication username |
| `Password` | `string` | `""` | Replication password |
| `ReplicationTransportSecurity` | `MySqlCdcReplicationTransportSecurity?` | `null` | Transport of the binlog replication stream. Required; see [Transport of the replication stream](#transport-of-the-replication-stream) |
| `ServerId` | `long` | `1` | Unique server ID for this replication client |
| `UseGtid` | `bool` | `true` | Use GTID-based tracking (recommended) |
| `IncludeDatabases` | `string[]` | `[]` | Databases to include (empty = all) |
| `IncludeTables` | `string[]` | `[]` | Tables to include as `database.table` (empty = all) |

### Transport of the replication stream

`ReplicationTransportSecurity` sets how the binlog replication stream travels between the connector and the server. It has no default: the application chooses one of two values.

| `MySqlCdcReplicationTransportSecurity` value | Behaviour | Warning (EventId) |
| --- | --- | --- |
| `EncryptedWithoutCertificateValidation` | Encrypted with TLS; the server certificate is not validated, so the protection of the password and the data depends on a trusted network path. The connection fails when the server offers no TLS and never falls back to an unencrypted stream | 12001 |
| `Unencrypted` | No TLS; the user name and the changed data travel unencrypted and the password has no transport protection. Use only on a trusted network. | 12002 |

- **Certificate limitation**: with `EncryptedWithoutCertificateValidation` the stream is encrypted, but the connector does not check the identity of the server it connects to. Neither value validates a certificate.
- **Recommendation**: keep the connector and the server on a private network, or connect them through a tunnel that verifies the server.
- **Scope**: the option governs only the binlog replication stream. The connection that reads the binlog position is configured through `ConnectionString`, and by default it uses TLS only if the server offers it. Set `SslMode` in it, for example `SslMode=VerifyFull`.
- **Validation**: when `ReplicationTransportSecurity` is not set, or holds an undefined value, registration and host startup fail with `Microsoft.Extensions.Options.OptionsValidationException`. If the application registers its own `MySqlCdcOptions` instance, this validation does not run for that instance, and streaming returns an error instead of connecting when it has no valid choice.
- **Warnings**: the connector logs one warning per connector instance, when it first opens the replication stream, describing the options it actually uses (including an application-registered instance). It is independent of the `AllowLocalEndpoints` warning, which is logged at startup.

### Endpoint validation

`Encina.Validation.EndpointValidator` checks `Hostname` and every server inside `ConnectionString` (issue #852). A host is rejected when it is loopback (`127.0.0.0/8`, `::1`, `localhost`, `*.localhost`), link-local (`169.254.0.0/16`, `fe80::/10`), a cloud metadata endpoint (for example `169.254.169.254`) or an unspecified address (`0.0.0.0/8`, `::`), including IPv4-mapped IPv6, decimal, octal and hex IPv4 forms and trailing dots. Private ranges (RFC 1918, `fc00::/7`) are allowed. A Unix socket, named pipe or shared memory connection counts as local.

- `AllowLocalEndpoints = true` is the only opt-out and covers loopback and local sockets only; it logs one warning per options instance at startup. Link-local, metadata and unspecified addresses are always rejected.
- The default `Hostname` of `localhost` therefore fails unless `AllowLocalEndpoints` is `true`. Set it for local development or a database on the same host:

  ```csharp
  services.AddEncinaCdcMySql(opts =>
  {
      opts.ConnectionString = "Server=localhost;Database=mydb;User=cdc_user;Password=...";
      opts.Hostname = "localhost";
      opts.AllowLocalEndpoints = true;   // local development only
      opts.ReplicationTransportSecurity =
          MySqlCdcReplicationTransportSecurity.EncryptedWithoutCertificateValidation;
  });
  ```

- Validation runs when `AddEncinaCdcMySql` is called (it throws `Microsoft.Extensions.Options.OptionsValidationException`) and again at host startup. Error messages never echo the configured host or connection string.
- Only literal hosts are checked. A DNS name that resolves to an internal address (DNS rebinding) is not detected at configuration time.

## Position Tracking

`MySqlCdcPosition` supports two tracking modes:

**GTID mode** (recommended):

```csharp
var position = new MySqlCdcPosition("3E11FA47-71CA-11E1-9E33-C80AA9429562:1-23");
position.GtidSet;         // "3E11FA47-..."
position.ToString();      // "GTID:3E11FA47-..."
```

**File/position mode**:

```csharp
var position = new MySqlCdcPosition("mysql-bin.000003", 12345);
position.BinlogFileName;  // "mysql-bin.000003"
position.BinlogPosition;  // 12345
position.ToString();      // "Binlog:mysql-bin.000003:12345"
```

Both serialize to UTF-8 JSON via `ToBytes()` / `FromBytes()`.

## Limitations

- **Server ID uniqueness**: Each replication client must have a unique `ServerId`
- **Binlog retention**: Binary logs are rotated; ensure retention covers your processing window
- **GTID recommended**: File/position tracking can break after failover
- **Separate credentials**: Replication requires dedicated MySQL user with replication privileges

## Health Check

`MySqlCdcHealthCheck` verifies that the connector is reachable and that the position store is accessible. To reach the connector it tests only the position connection (`ConnectionString`), not the binlog replication stream.
