```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     | 3           |  2.486 μs | 0.0059 μs | 0.0031 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     | 3           |  4.215 μs | 0.0450 μs | 0.0268 μs |  1.70 |    0.01 | 0.2213 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     | 3           |  3.201 μs | 0.0126 μs | 0.0084 μs |  1.29 |    0.00 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     | 3           |  5.147 μs | 0.0308 μs | 0.0161 μs |  2.07 |    0.01 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     | 3           |  3.045 μs | 0.0145 μs | 0.0086 μs |  1.22 |    0.00 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 3           | 17.864 μs | 0.2155 μs | 0.1127 μs |  7.18 |    0.04 | 1.0681 | 0.0305 |  17.85 KB |        7.85 |
|                            |            |                |             |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | MediumRun  | 15             | 2           | 10          |  2.436 μs | 0.0123 μs | 0.0173 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | MediumRun  | 15             | 2           | 10          |  4.209 μs | 0.0164 μs | 0.0245 μs |  1.73 |    0.02 | 0.2213 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | MediumRun  | 15             | 2           | 10          |  3.229 μs | 0.0099 μs | 0.0145 μs |  1.33 |    0.01 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | MediumRun  | 15             | 2           | 10          |  5.163 μs | 0.0259 μs | 0.0371 μs |  2.12 |    0.02 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | MediumRun  | 15             | 2           | 10          |  3.092 μs | 0.0132 μs | 0.0189 μs |  1.27 |    0.01 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | MediumRun  | 15             | 2           | 10          | 17.722 μs | 0.0380 μs | 0.0533 μs |  7.27 |    0.06 | 1.0681 | 0.0305 |  17.85 KB |        7.85 |
