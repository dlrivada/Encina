```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     | 3           |  2.353 μs | 0.0134 μs | 0.0080 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     | 3           |  4.083 μs | 0.0445 μs | 0.0294 μs |  1.74 |    0.01 | 0.2213 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     | 3           |  3.153 μs | 0.0369 μs | 0.0244 μs |  1.34 |    0.01 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     | 3           |  4.920 μs | 0.0327 μs | 0.0216 μs |  2.09 |    0.01 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     | 3           |  2.948 μs | 0.0211 μs | 0.0126 μs |  1.25 |    0.01 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 3           | 18.167 μs | 0.1682 μs | 0.1001 μs |  7.72 |    0.05 | 1.0681 | 0.0305 |  17.85 KB |        7.85 |
|                            |            |                |             |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | MediumRun  | 15             | 2           | 10          |  2.346 μs | 0.0080 μs | 0.0117 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | MediumRun  | 15             | 2           | 10          |  4.055 μs | 0.0291 μs | 0.0426 μs |  1.73 |    0.02 | 0.2213 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | MediumRun  | 15             | 2           | 10          |  3.090 μs | 0.0137 μs | 0.0205 μs |  1.32 |    0.01 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | MediumRun  | 15             | 2           | 10          |  4.924 μs | 0.0180 μs | 0.0264 μs |  2.10 |    0.02 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | MediumRun  | 15             | 2           | 10          |  2.924 μs | 0.0160 μs | 0.0240 μs |  1.25 |    0.01 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | MediumRun  | 15             | 2           | 10          | 17.297 μs | 0.0741 μs | 0.1087 μs |  7.37 |    0.06 | 1.0681 | 0.0305 |  17.85 KB |        7.85 |
