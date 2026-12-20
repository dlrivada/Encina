```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.65 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                  | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |------------ |---------:|----------:|----------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3           | 3.025 μs | 0.0240 μs | 0.0159 μs | 3.025 μs |  1.04 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3           | 5.217 μs | 0.0353 μs | 0.0233 μs | 5.213 μs |  1.80 |    0.01 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3           | 2.860 μs | 0.0172 μs | 0.0114 μs | 2.861 μs |  0.99 |    0.01 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3           | 3.168 μs | 0.0180 μs | 0.0107 μs | 3.167 μs |  1.09 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           | 1.876 μs | 0.0134 μs | 0.0070 μs | 1.875 μs |  0.65 |    0.00 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3           | 4.502 μs | 0.1794 μs | 0.1187 μs | 4.465 μs |  1.56 |    0.04 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           | 2.895 μs | 0.0194 μs | 0.0128 μs | 2.895 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
|                         |            |                |             |             |          |           |           |          |       |         |        |        |           |             |
| EncryptString_Medium    | MediumRun  | 15             | 2           | 10          | 3.157 μs | 0.1126 μs | 0.1614 μs | 3.148 μs |  1.09 |    0.06 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | MediumRun  | 15             | 2           | 10          | 4.761 μs | 0.0170 μs | 0.0249 μs | 4.761 μs |  1.65 |    0.02 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | MediumRun  | 15             | 2           | 10          | 2.937 μs | 0.0701 μs | 0.0983 μs | 2.860 μs |  1.02 |    0.03 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | MediumRun  | 15             | 2           | 10          | 3.203 μs | 0.0148 μs | 0.0222 μs | 3.201 μs |  1.11 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | MediumRun  | 15             | 2           | 10          | 2.067 μs | 0.0057 μs | 0.0082 μs | 2.070 μs |  0.72 |    0.01 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | MediumRun  | 15             | 2           | 10          | 4.516 μs | 0.1322 μs | 0.1979 μs | 4.505 μs |  1.56 |    0.07 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | MediumRun  | 15             | 2           | 10          | 2.888 μs | 0.0162 μs | 0.0237 μs | 2.881 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
