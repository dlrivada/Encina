```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  1.734 μs |  0.0450 μs | 0.0298 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  3.194 μs |  0.0681 μs | 0.0450 μs |  1.84 |    0.04 | 0.2251 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  2.356 μs |  0.0635 μs | 0.0420 μs |  1.36 |    0.03 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  3.881 μs |  0.0844 μs | 0.0558 μs |  2.24 |    0.05 | 0.3014 | 0.0038 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  2.281 μs |  0.0391 μs | 0.0259 μs |  1.32 |    0.03 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 14.584 μs |  0.3911 μs | 0.2587 μs |  8.41 |    0.20 | 1.0834 | 0.0458 |  17.85 KB |        7.85 |
|                            |            |                |             |           |            |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  1.748 μs |  0.2489 μs | 0.0136 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  3.223 μs |  0.8696 μs | 0.0477 μs |  1.84 |    0.03 | 0.2251 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  2.442 μs |  0.7743 μs | 0.0424 μs |  1.40 |    0.02 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  3.897 μs |  0.8515 μs | 0.0467 μs |  2.23 |    0.03 | 0.3014 | 0.0038 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  2.136 μs |  0.5101 μs | 0.0280 μs |  1.22 |    0.02 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 14.693 μs | 12.7350 μs | 0.6980 μs |  8.41 |    0.35 | 1.0834 | 0.0458 |  17.85 KB |        7.85 |
