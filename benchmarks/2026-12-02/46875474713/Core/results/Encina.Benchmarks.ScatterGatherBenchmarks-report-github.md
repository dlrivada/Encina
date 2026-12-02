```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  3.610 μs | 0.0138 μs | 0.0091 μs |  1.00 |    0.00 | 0.1526 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  6.173 μs | 0.0650 μs | 0.0430 μs |  1.71 |    0.01 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  4.556 μs | 0.0102 μs | 0.0054 μs |  1.26 |    0.00 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  7.470 μs | 0.0289 μs | 0.0191 μs |  2.07 |    0.01 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  4.565 μs | 0.0119 μs | 0.0079 μs |  1.26 |    0.00 | 0.1984 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 26.483 μs | 0.0915 μs | 0.0544 μs |  7.34 |    0.02 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  3.561 μs | 0.6486 μs | 0.0356 μs |  1.00 |    0.00 | 0.1526 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  6.135 μs | 0.2175 μs | 0.0119 μs |  1.72 |    0.02 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  4.593 μs | 0.2472 μs | 0.0135 μs |  1.29 |    0.01 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  7.384 μs | 0.2320 μs | 0.0127 μs |  2.07 |    0.02 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  4.471 μs | 0.3794 μs | 0.0208 μs |  1.26 |    0.01 | 0.1984 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 25.734 μs | 1.2688 μs | 0.0695 μs |  7.23 |    0.06 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
