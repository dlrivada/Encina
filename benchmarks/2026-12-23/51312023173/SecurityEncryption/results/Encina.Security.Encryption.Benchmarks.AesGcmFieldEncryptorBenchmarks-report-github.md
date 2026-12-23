```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.47GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3.898 μs | 0.0344 μs | 0.0228 μs |  1.04 | 0.0458 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 6.487 μs | 0.0443 μs | 0.0293 μs |  1.73 | 0.0229 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3.713 μs | 0.0207 μs | 0.0137 μs |  0.99 | 0.0153 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3.847 μs | 0.0188 μs | 0.0124 μs |  1.02 | 0.0458 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.650 μs | 0.0083 μs | 0.0049 μs |  0.70 | 0.0114 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 6.039 μs | 0.0306 μs | 0.0182 μs |  1.61 | 0.5035 | 0.0153 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3.760 μs | 0.0121 μs | 0.0080 μs |  1.00 | 0.0153 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 3.903 μs | 0.2283 μs | 0.0125 μs |  1.05 | 0.0458 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 6.424 μs | 0.1637 μs | 0.0090 μs |  1.73 | 0.0229 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 3.666 μs | 0.2088 μs | 0.0114 μs |  0.99 | 0.0153 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 3.770 μs | 0.1777 μs | 0.0097 μs |  1.01 | 0.0458 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 2.605 μs | 0.0229 μs | 0.0013 μs |  0.70 | 0.0114 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 5.883 μs | 0.4789 μs | 0.0263 μs |  1.58 | 0.5035 | 0.0153 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 3.720 μs | 0.5865 μs | 0.0321 μs |  1.00 | 0.0153 |      - |     456 B |        1.00 |
