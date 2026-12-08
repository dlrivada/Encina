```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.13 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3.558 μs | 0.0326 μs | 0.0215 μs |  1.05 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 5.810 μs | 0.0501 μs | 0.0331 μs |  1.72 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3.371 μs | 0.0153 μs | 0.0091 μs |  1.00 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3.452 μs | 0.0170 μs | 0.0113 μs |  1.02 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.444 μs | 0.0052 μs | 0.0034 μs |  0.72 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 5.508 μs | 0.0106 μs | 0.0070 μs |  1.63 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3.382 μs | 0.0136 μs | 0.0081 μs |  1.00 | 0.0038 |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 3.503 μs | 0.0257 μs | 0.0014 μs |  1.04 | 0.0114 |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 5.799 μs | 0.1674 μs | 0.0092 μs |  1.72 | 0.0076 |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 3.318 μs | 0.2370 μs | 0.0130 μs |  0.98 | 0.0038 |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 3.438 μs | 0.0648 μs | 0.0036 μs |  1.02 | 0.0114 |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 2.413 μs | 0.1170 μs | 0.0064 μs |  0.72 | 0.0038 |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 5.520 μs | 0.1679 μs | 0.0092 μs |  1.64 | 0.1450 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 3.373 μs | 0.0344 μs | 0.0019 μs |  1.00 | 0.0038 |     456 B |        1.00 |
