```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.67GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 2.356 μs | 0.0490 μs | 0.0324 μs |  1.01 |    0.06 | 0.0114 |      - |    1168 B |        2.61 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 4.085 μs | 0.0749 μs | 0.0495 μs |  1.75 |    0.11 | 0.0076 |      - |     664 B |        1.48 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.116 μs | 0.2058 μs | 0.1362 μs |  0.90 |    0.08 | 0.0038 |      - |     448 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 2.349 μs | 0.0250 μs | 0.0165 μs |  1.00 |    0.06 | 0.0114 |      - |    1168 B |        2.61 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.834 μs | 0.1730 μs | 0.1144 μs |  0.78 |    0.07 | 0.0038 |      - |     320 B |        0.71 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3.750 μs | 0.1273 μs | 0.0842 μs |  1.60 |    0.10 | 0.1488 | 0.0038 |   12688 B |       28.32 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.349 μs | 0.2354 μs | 0.1557 μs |  1.00 |    0.09 | 0.0038 |      - |     448 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 2.337 μs | 0.1135 μs | 0.0062 μs |  0.92 |    0.01 | 0.0114 |      - |    1168 B |        2.61 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 4.544 μs | 0.3465 μs | 0.0190 μs |  1.80 |    0.02 | 0.0076 |      - |     664 B |        1.48 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.298 μs | 1.4328 μs | 0.0785 μs |  0.91 |    0.03 | 0.0038 |      - |     448 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.366 μs | 2.2518 μs | 0.1234 μs |  0.93 |    0.04 | 0.0114 |      - |    1168 B |        2.61 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.694 μs | 0.0557 μs | 0.0031 μs |  0.67 |    0.01 | 0.0038 |      - |     320 B |        0.71 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 3.748 μs | 1.7399 μs | 0.0954 μs |  1.48 |    0.04 | 0.1488 | 0.0038 |   12688 B |       28.32 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.531 μs | 0.4764 μs | 0.0261 μs |  1.00 |    0.01 | 0.0038 |      - |     448 B |        1.00 |
