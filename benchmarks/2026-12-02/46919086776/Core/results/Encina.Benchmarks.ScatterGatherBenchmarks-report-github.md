```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  1.965 μs |  0.1660 μs | 0.0868 μs |  1.00 |    0.00 | 0.1526 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  3.774 μs |  0.4957 μs | 0.3279 μs |  1.92 |    0.18 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  2.845 μs |  0.2129 μs | 0.1408 μs |  1.45 |    0.09 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  4.143 μs |  0.2309 μs | 0.1374 μs |  2.11 |    0.11 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  2.471 μs |  0.1656 μs | 0.1095 μs |  1.26 |    0.08 | 0.2022 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 16.377 μs |  1.3804 μs | 0.9130 μs |  8.35 |    0.57 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
|                            |            |                |             |           |            |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  1.957 μs |  1.4710 μs | 0.0806 μs |  1.00 |    0.00 | 0.1545 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  3.790 μs |  0.5525 μs | 0.0303 μs |  1.94 |    0.07 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  2.778 μs |  3.0150 μs | 0.1653 μs |  1.42 |    0.09 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  4.753 μs |  8.8986 μs | 0.4878 μs |  2.43 |    0.23 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  2.533 μs |  3.3054 μs | 0.1812 μs |  1.30 |    0.09 | 0.2022 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 16.106 μs | 15.0677 μs | 0.8259 μs |  8.24 |    0.47 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
