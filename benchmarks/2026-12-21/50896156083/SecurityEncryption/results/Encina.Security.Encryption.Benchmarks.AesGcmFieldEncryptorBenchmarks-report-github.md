```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3.055 μs | 0.0449 μs | 0.0297 μs |  0.98 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 5.244 μs | 0.0228 μs | 0.0136 μs |  1.68 |    0.01 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 2.849 μs | 0.0284 μs | 0.0188 μs |  0.92 |    0.01 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3.002 μs | 0.0230 μs | 0.0152 μs |  0.96 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 1.888 μs | 0.0044 μs | 0.0026 μs |  0.61 |    0.00 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 4.248 μs | 0.0639 μs | 0.0423 μs |  1.36 |    0.01 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3.114 μs | 0.0134 μs | 0.0080 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 3.012 μs | 1.1799 μs | 0.0647 μs |  1.05 |    0.02 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 4.769 μs | 0.2658 μs | 0.0146 μs |  1.67 |    0.00 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 2.840 μs | 0.1652 μs | 0.0091 μs |  0.99 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 3.025 μs | 0.6031 μs | 0.0331 μs |  1.06 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 1.881 μs | 0.2344 μs | 0.0128 μs |  0.66 |    0.00 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 4.287 μs | 1.4983 μs | 0.0821 μs |  1.50 |    0.02 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 2.862 μs | 0.0822 μs | 0.0045 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
