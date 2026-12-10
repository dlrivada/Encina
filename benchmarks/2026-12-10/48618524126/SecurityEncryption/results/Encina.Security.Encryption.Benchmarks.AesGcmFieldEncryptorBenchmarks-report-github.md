```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.7 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3.909 μs | 0.0179 μs | 0.0118 μs |  1.01 | 0.0458 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 6.503 μs | 0.0358 μs | 0.0237 μs |  1.68 | 0.0229 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3.777 μs | 0.0146 μs | 0.0087 μs |  0.98 | 0.0153 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3.773 μs | 0.0115 μs | 0.0060 μs |  0.98 | 0.0458 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.635 μs | 0.0092 μs | 0.0061 μs |  0.68 | 0.0114 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 5.817 μs | 0.0756 μs | 0.0500 μs |  1.51 | 0.5035 | 0.0153 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3.861 μs | 0.0327 μs | 0.0216 μs |  1.00 | 0.0153 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 3.957 μs | 0.2805 μs | 0.0154 μs |  1.09 | 0.0458 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 6.210 μs | 0.4221 μs | 0.0231 μs |  1.70 | 0.0229 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 3.668 μs | 0.1637 μs | 0.0090 μs |  1.01 | 0.0153 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 3.797 μs | 0.0982 μs | 0.0054 μs |  1.04 | 0.0458 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 2.546 μs | 0.1259 μs | 0.0069 μs |  0.70 | 0.0114 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 5.912 μs | 0.3900 μs | 0.0214 μs |  1.62 | 0.5035 | 0.0153 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 3.647 μs | 0.5019 μs | 0.0275 μs |  1.00 | 0.0153 |      - |     456 B |        1.00 |
