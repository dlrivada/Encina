```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.56 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 2.186 μs | 0.0203 μs | 0.0134 μs |  1.09 |    0.01 | 0.0114 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3.488 μs | 0.0133 μs | 0.0088 μs |  1.74 |    0.01 | 0.0076 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.036 μs | 0.0083 μs | 0.0049 μs |  1.02 |    0.01 | 0.0038 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 2.199 μs | 0.0066 μs | 0.0040 μs |  1.10 |    0.01 | 0.0114 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.438 μs | 0.0052 μs | 0.0035 μs |  0.72 |    0.00 | 0.0038 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3.401 μs | 0.1700 μs | 0.1012 μs |  1.70 |    0.05 | 0.1488 | 0.0038 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.004 μs | 0.0165 μs | 0.0109 μs |  1.00 |    0.00 | 0.0038 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 2.158 μs | 0.1111 μs | 0.0061 μs |  1.03 |    0.00 | 0.0114 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 3.479 μs | 0.0531 μs | 0.0029 μs |  1.67 |    0.00 | 0.0076 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 1.981 μs | 0.2144 μs | 0.0118 μs |  0.95 |    0.01 | 0.0038 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.122 μs | 0.0795 μs | 0.0044 μs |  1.02 |    0.00 | 0.0114 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.425 μs | 0.0268 μs | 0.0015 μs |  0.68 |    0.00 | 0.0038 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 3.260 μs | 0.2454 μs | 0.0135 μs |  1.56 |    0.01 | 0.1488 | 0.0038 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.085 μs | 0.0706 μs | 0.0039 μs |  1.00 |    0.00 | 0.0038 |      - |     456 B |        1.00 |
