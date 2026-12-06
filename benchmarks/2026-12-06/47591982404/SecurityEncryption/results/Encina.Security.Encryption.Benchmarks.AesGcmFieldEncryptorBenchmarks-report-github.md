```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                  | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3           | 2.242 μs | 0.0312 μs | 0.0186 μs |  1.10 |    0.01 | 0.0114 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3           | 3.509 μs | 0.0431 μs | 0.0256 μs |  1.71 |    0.02 | 0.0076 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3           | 2.036 μs | 0.0109 μs | 0.0072 μs |  0.99 |    0.01 | 0.0038 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3           | 2.174 μs | 0.0898 μs | 0.0470 μs |  1.06 |    0.02 | 0.0114 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           | 1.391 μs | 0.0054 μs | 0.0036 μs |  0.68 |    0.00 | 0.0038 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3           | 4.026 μs | 0.0547 μs | 0.0362 μs |  1.97 |    0.02 | 0.1450 |      - |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           | 2.047 μs | 0.0174 μs | 0.0115 μs |  1.00 |    0.00 | 0.0038 |      - |     456 B |        1.00 |
|                         |            |                |             |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | MediumRun  | 15             | 2           | 10          | 2.198 μs | 0.0245 μs | 0.0335 μs |  1.05 |    0.04 | 0.0114 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | MediumRun  | 15             | 2           | 10          | 3.515 μs | 0.0887 μs | 0.1244 μs |  1.68 |    0.08 | 0.0076 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | MediumRun  | 15             | 2           | 10          | 2.023 μs | 0.0343 μs | 0.0492 μs |  0.97 |    0.04 | 0.0038 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | MediumRun  | 15             | 2           | 10          | 2.132 μs | 0.0270 μs | 0.0370 μs |  1.02 |    0.04 | 0.0114 |      - |    1176 B |        2.58 |
| DecryptString_Short     | MediumRun  | 15             | 2           | 10          | 1.494 μs | 0.0411 μs | 0.0602 μs |  0.71 |    0.04 | 0.0038 |      - |     320 B |        0.70 |
| EncryptString_Long      | MediumRun  | 15             | 2           | 10          | 3.696 μs | 0.1060 μs | 0.1587 μs |  1.77 |    0.10 | 0.1488 | 0.0038 |   12696 B |       27.84 |
| EncryptString_Short     | MediumRun  | 15             | 2           | 10          | 2.093 μs | 0.0566 μs | 0.0830 μs |  1.00 |    0.00 | 0.0038 |      - |     456 B |        1.00 |
