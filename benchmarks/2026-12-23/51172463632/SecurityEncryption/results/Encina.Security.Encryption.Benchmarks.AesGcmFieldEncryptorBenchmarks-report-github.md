```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 2.210 μs | 0.0122 μs | 0.0081 μs |  1.07 |    0.00 | 0.0114 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3.549 μs | 0.0044 μs | 0.0026 μs |  1.72 |    0.00 | 0.0076 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 1.999 μs | 0.0164 μs | 0.0108 μs |  0.97 |    0.01 | 0.0038 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 2.171 μs | 0.0090 μs | 0.0059 μs |  1.05 |    0.00 | 0.0114 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.406 μs | 0.0052 μs | 0.0034 μs |  0.68 |    0.00 | 0.0038 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3.859 μs | 0.2902 μs | 0.1919 μs |  1.87 |    0.09 | 0.1488 | 0.0038 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.065 μs | 0.0098 μs | 0.0059 μs |  1.00 |    0.00 | 0.0038 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 2.201 μs | 0.0694 μs | 0.0038 μs |  1.07 |    0.00 | 0.0114 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 3.509 μs | 0.3088 μs | 0.0169 μs |  1.71 |    0.01 | 0.0076 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 1.990 μs | 0.0971 μs | 0.0053 μs |  0.97 |    0.00 | 0.0038 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 2.153 μs | 0.0191 μs | 0.0010 μs |  1.05 |    0.00 | 0.0114 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.406 μs | 0.0211 μs | 0.0012 μs |  0.68 |    0.00 | 0.0038 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 4.002 μs | 0.2347 μs | 0.0129 μs |  1.95 |    0.01 | 0.1450 |      - |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.053 μs | 0.0272 μs | 0.0015 μs |  1.00 |    0.00 | 0.0038 |      - |     456 B |        1.00 |
