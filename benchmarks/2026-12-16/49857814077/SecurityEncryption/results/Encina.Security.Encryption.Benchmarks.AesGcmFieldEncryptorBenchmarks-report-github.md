```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                  | Job        | IterationCount | LaunchCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |----------- |--------------- |------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| EncryptString_Medium    | Job-YFEFPZ | 10             | Default     | 4.298 μs | 0.0435 μs | 0.0288 μs |  1.07 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | Job-YFEFPZ | 10             | Default     | 6.723 μs | 0.0300 μs | 0.0178 μs |  1.68 |    0.01 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | Job-YFEFPZ | 10             | Default     | 3.721 μs | 0.0254 μs | 0.0151 μs |  0.93 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | Job-YFEFPZ | 10             | Default     | 3.937 μs | 0.0405 μs | 0.0268 μs |  0.98 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | Job-YFEFPZ | 10             | Default     | 2.438 μs | 0.0211 μs | 0.0139 μs |  0.61 |    0.00 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | Job-YFEFPZ | 10             | Default     | 6.906 μs | 0.0959 μs | 0.0634 μs |  1.72 |    0.02 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | Job-YFEFPZ | 10             | Default     | 4.006 μs | 0.0173 μs | 0.0115 μs |  1.00 |    0.00 | 0.0229 |      - |     456 B |        1.00 |
|                         |            |                |             |          |           |           |       |         |        |        |           |             |
| EncryptString_Medium    | ShortRun   | 3              | 1           | 3.991 μs | 0.0670 μs | 0.0037 μs |  1.06 |    0.00 | 0.0687 |      - |    1176 B |        2.58 |
| EncryptDecryptRoundtrip | ShortRun   | 3              | 1           | 6.316 μs | 0.2363 μs | 0.0130 μs |  1.68 |    0.01 | 0.0381 |      - |     672 B |        1.47 |
| EncryptBytes_Short      | ShortRun   | 3              | 1           | 3.678 μs | 0.5366 μs | 0.0294 μs |  0.98 |    0.01 | 0.0267 |      - |     456 B |        1.00 |
| EncryptBytes_Medium     | ShortRun   | 3              | 1           | 3.945 μs | 0.6047 μs | 0.0331 μs |  1.05 |    0.01 | 0.0687 |      - |    1176 B |        2.58 |
| DecryptString_Short     | ShortRun   | 3              | 1           | 2.474 μs | 0.3314 μs | 0.0182 μs |  0.66 |    0.00 | 0.0191 |      - |     320 B |        0.70 |
| EncryptString_Long      | ShortRun   | 3              | 1           | 6.384 μs | 1.1156 μs | 0.0612 μs |  1.70 |    0.01 | 0.7553 | 0.0305 |   12696 B |       27.84 |
| EncryptString_Short     | ShortRun   | 3              | 1           | 3.758 μs | 0.2359 μs | 0.0129 μs |  1.00 |    0.00 | 0.0267 |      - |     456 B |        1.00 |
