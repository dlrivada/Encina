```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.76 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 2.314 μs | 0.0084 μs | 0.0050 μs |  1.07 |    0.00 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3.755 μs | 0.0077 μs | 0.0040 μs |  1.74 |    0.01 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.177 μs | 0.0076 μs | 0.0050 μs |  1.01 |    0.00 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 2.313 μs | 0.0109 μs | 0.0072 μs |  1.07 |    0.00 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.502 μs | 0.0024 μs | 0.0014 μs |  0.69 |    0.00 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 4.039 μs | 0.0747 μs | 0.0494 μs |  1.87 |    0.02 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.161 μs | 0.0095 μs | 0.0063 μs |  1.00 |    0.00 | 0.0038 |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 2.356 μs | 0.1113 μs | 0.0061 μs |  1.08 |    0.00 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 3.774 μs | 0.2518 μs | 0.0138 μs |  1.73 |    0.01 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.199 μs | 0.0329 μs | 0.0018 μs |  1.01 |    0.00 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.303 μs | 0.0356 μs | 0.0020 μs |  1.06 |    0.00 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.541 μs | 0.0390 μs | 0.0021 μs |  0.71 |    0.00 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 3.975 μs | 1.0201 μs | 0.0559 μs |  1.83 |    0.02 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.176 μs | 0.0155 μs | 0.0009 μs |  1.00 |    0.00 | 0.0038 |     456 B |        1.00 |
