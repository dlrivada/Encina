```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  1.720 μs | 0.0372 μs | 0.0221 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  3.139 μs | 0.0490 μs | 0.0256 μs |  1.83 |    0.03 | 0.2251 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  2.384 μs | 0.0381 μs | 0.0227 μs |  1.39 |    0.02 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  3.835 μs | 0.0998 μs | 0.0660 μs |  2.23 |    0.05 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  2.298 μs | 0.0439 μs | 0.0291 μs |  1.34 |    0.02 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 14.485 μs | 0.2340 μs | 0.1548 μs |  8.42 |    0.13 | 1.0834 | 0.0458 |  17.85 KB |        7.85 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  1.760 μs | 1.5222 μs | 0.0834 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  3.082 μs | 0.4230 μs | 0.0232 μs |  1.75 |    0.07 | 0.2251 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  2.442 μs | 2.2668 μs | 0.1242 μs |  1.39 |    0.08 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  3.803 μs | 0.9650 μs | 0.0529 μs |  2.16 |    0.09 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  2.208 μs | 1.0350 μs | 0.0567 μs |  1.26 |    0.06 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 14.404 μs | 2.8238 μs | 0.1548 μs |  8.20 |    0.34 | 1.0834 | 0.0458 |  17.85 KB |        7.85 |
