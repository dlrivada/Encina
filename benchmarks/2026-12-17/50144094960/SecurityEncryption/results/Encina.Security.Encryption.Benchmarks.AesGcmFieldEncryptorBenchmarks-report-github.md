```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 2.196 μs | 0.0144 μs | 0.0095 μs |  1.08 |    0.01 | 0.0114 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3.534 μs | 0.0097 μs | 0.0064 μs |  1.74 |    0.00 | 0.0076 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.023 μs | 0.0143 μs | 0.0094 μs |  1.00 |    0.00 | 0.0038 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 2.145 μs | 0.0245 μs | 0.0162 μs |  1.06 |    0.01 | 0.0114 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.419 μs | 0.0041 μs | 0.0027 μs |  0.70 |    0.00 | 0.0038 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3.612 μs | 0.1514 μs | 0.1001 μs |  1.78 |    0.05 | 0.1488 | 0.0038 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.030 μs | 0.0075 μs | 0.0044 μs |  1.00 |    0.00 | 0.0038 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 2.111 μs | 0.1138 μs | 0.0062 μs |  1.04 |    0.00 | 0.0114 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 3.476 μs | 0.2741 μs | 0.0150 μs |  1.72 |    0.01 | 0.0076 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.033 μs | 0.1482 μs | 0.0081 μs |  1.00 |    0.00 | 0.0038 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.121 μs | 0.3143 μs | 0.0172 μs |  1.05 |    0.01 | 0.0114 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.416 μs | 0.0493 μs | 0.0027 μs |  0.70 |    0.00 | 0.0038 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 3.437 μs | 0.2685 μs | 0.0147 μs |  1.70 |    0.01 | 0.1488 | 0.0038 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.023 μs | 0.0919 μs | 0.0050 μs |  1.00 |    0.00 | 0.0038 |      - |     456 B |        1.00 |
