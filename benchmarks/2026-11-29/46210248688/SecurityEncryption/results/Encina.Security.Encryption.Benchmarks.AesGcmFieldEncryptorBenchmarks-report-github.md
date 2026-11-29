```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3


```
| Method                  | Job        | IterationCount | LaunchCount | WarmupCount | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |------------ |---------:|----------:|----------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 3           | 3.953 μs | 0.0348 μs | 0.0230 μs | 3.948 μs |  1.06 |    0.01 | 0.0687 |      - |    1168 B |        2.61 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 3           | 6.643 μs | 0.0430 μs | 0.0225 μs | 6.632 μs |  1.78 |    0.01 | 0.0381 |      - |     664 B |        1.48 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3           | 3.696 μs | 0.0105 μs | 0.0069 μs | 3.694 μs |  0.99 |    0.00 | 0.0267 |      - |     448 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3           | 4.169 μs | 0.0092 μs | 0.0055 μs | 4.169 μs |  1.12 |    0.00 | 0.0687 |      - |    1168 B |        2.61 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           | 3.034 μs | 0.0134 μs | 0.0089 μs | 3.030 μs |  0.81 |    0.00 | 0.0191 |      - |     320 B |        0.71 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 3           | 6.073 μs | 0.1166 μs | 0.0771 μs | 6.053 μs |  1.62 |    0.02 | 0.7553 | 0.0305 |   12688 B |       28.32 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 3           | 3.738 μs | 0.0123 μs | 0.0073 μs | 3.737 μs |  1.00 |    0.00 | 0.0267 |      - |     448 B |        1.00 |
|                         |            |                |             |             |          |           |           |          |       |         |        |        |           |             |
| EncryptString_Medium    | MediumRun  | 15             | 2           | 10          | 4.138 μs | 0.0980 μs | 0.1406 μs | 4.039 μs |  1.06 |    0.05 | 0.0687 |      - |    1168 B |        2.61 |
| EncryptDecryptRoundtrip | MediumRun  | 15             | 2           | 10          | 6.713 μs | 0.0434 μs | 0.0608 μs | 6.688 μs |  1.71 |    0.05 | 0.0381 |      - |     664 B |        1.48 |
| EncryptBytes_Short      | MediumRun  | 15             | 2           | 10          | 4.016 μs | 0.0145 μs | 0.0203 μs | 4.010 μs |  1.03 |    0.03 | 0.0229 |      - |     448 B |        1.00 |
| EncryptBytes_Medium     | MediumRun  | 15             | 2           | 10          | 3.920 μs | 0.0104 μs | 0.0146 μs | 3.917 μs |  1.00 |    0.03 | 0.0687 |      - |    1168 B |        2.61 |
| DecryptString_Short     | MediumRun  | 15             | 2           | 10          | 2.932 μs | 0.0719 μs | 0.1053 μs | 3.016 μs |  0.75 |    0.03 | 0.0191 |      - |     320 B |        0.71 |
| EncryptString_Long      | MediumRun  | 15             | 2           | 10          | 6.164 μs | 0.0685 μs | 0.1025 μs | 6.182 μs |  1.57 |    0.05 | 0.7553 | 0.0305 |   12688 B |       28.32 |
| EncryptString_Short     | MediumRun  | 15             | 2           | 10          | 3.919 μs | 0.0744 μs | 0.1091 μs | 3.833 μs |  1.00 |    0.04 | 0.0229 |      - |     448 B |        1.00 |
