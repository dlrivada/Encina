```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.12 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3.915 μs | 0.0266 μs | 0.0176 μs |  1.03 | 0.0458 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 6.249 μs | 0.0370 μs | 0.0220 μs |  1.65 | 0.0229 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3.663 μs | 0.0148 μs | 0.0098 μs |  0.97 | 0.0153 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3.755 μs | 0.0093 μs | 0.0055 μs |  0.99 | 0.0458 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.610 μs | 0.0102 μs | 0.0060 μs |  0.69 | 0.0114 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 5.959 μs | 0.0299 μs | 0.0198 μs |  1.57 | 0.5035 | 0.0153 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3.784 μs | 0.0160 μs | 0.0095 μs |  1.00 | 0.0153 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 3.932 μs | 0.3039 μs | 0.0167 μs |  1.07 | 0.0458 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 6.192 μs | 0.3633 μs | 0.0199 μs |  1.68 | 0.0229 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 3.675 μs | 0.3080 μs | 0.0169 μs |  1.00 | 0.0153 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 3.750 μs | 0.0544 μs | 0.0030 μs |  1.02 | 0.0458 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 2.553 μs | 0.1343 μs | 0.0074 μs |  0.69 | 0.0114 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 5.974 μs | 0.8708 μs | 0.0477 μs |  1.62 | 0.5035 | 0.0153 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 3.682 μs | 0.0531 μs | 0.0029 μs |  1.00 | 0.0153 |      - |     456 B |        1.00 |
