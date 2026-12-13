```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.79 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                  | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3           | 3.298 μs | 0.0295 μs | 0.0195 μs |  1.14 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3           | 4.785 μs | 0.0190 μs | 0.0113 μs |  1.66 |    0.01 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3           | 2.833 μs | 0.0237 μs | 0.0141 μs |  0.98 |    0.01 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3           | 2.989 μs | 0.0263 μs | 0.0174 μs |  1.03 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           | 1.856 μs | 0.0166 μs | 0.0110 μs |  0.64 |    0.00 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3           | 4.477 μs | 0.1734 μs | 0.1032 μs |  1.55 |    0.03 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           | 2.889 μs | 0.0182 μs | 0.0108 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
|                         |            |                |             |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | MediumRun  | 15             | 2           | 10          | 3.014 μs | 0.0214 μs | 0.0314 μs |  1.06 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | MediumRun  | 15             | 2           | 10          | 4.792 μs | 0.0154 μs | 0.0215 μs |  1.68 |    0.01 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | MediumRun  | 15             | 2           | 10          | 2.854 μs | 0.0093 μs | 0.0133 μs |  1.00 |    0.01 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | MediumRun  | 15             | 2           | 10          | 2.951 μs | 0.0248 μs | 0.0363 μs |  1.04 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | MediumRun  | 15             | 2           | 10          | 1.868 μs | 0.0072 μs | 0.0105 μs |  0.66 |    0.01 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | MediumRun  | 15             | 2           | 10          | 4.522 μs | 0.1081 μs | 0.1584 μs |  1.59 |    0.06 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | MediumRun  | 15             | 2           | 10          | 2.846 μs | 0.0109 μs | 0.0153 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
