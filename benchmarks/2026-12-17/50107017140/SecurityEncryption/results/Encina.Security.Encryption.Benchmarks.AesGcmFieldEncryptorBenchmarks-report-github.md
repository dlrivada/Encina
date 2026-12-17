```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.71 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 2.167 μs | 0.0155 μs | 0.0103 μs |  1.05 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3.464 μs | 0.0144 μs | 0.0095 μs |  1.68 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.025 μs | 0.0118 μs | 0.0078 μs |  0.98 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 2.187 μs | 0.0072 μs | 0.0043 μs |  1.06 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.459 μs | 0.0078 μs | 0.0051 μs |  0.71 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3.958 μs | 0.0067 μs | 0.0040 μs |  1.92 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.060 μs | 0.0099 μs | 0.0059 μs |  1.00 | 0.0038 |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 2.231 μs | 0.1454 μs | 0.0080 μs |  1.10 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 3.457 μs | 0.0220 μs | 0.0012 μs |  1.70 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.091 μs | 0.2553 μs | 0.0140 μs |  1.03 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.142 μs | 0.2102 μs | 0.0115 μs |  1.05 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.395 μs | 0.0440 μs | 0.0024 μs |  0.69 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 3.975 μs | 0.0402 μs | 0.0022 μs |  1.95 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.037 μs | 0.1288 μs | 0.0071 μs |  1.00 | 0.0038 |     456 B |        1.00 |
