```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.6 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  2.319 μs | 0.0193 μs | 0.0128 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  4.081 μs | 0.0565 μs | 0.0374 μs |  1.76 |    0.02 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.030 μs | 0.0356 μs | 0.0235 μs |  1.31 |    0.01 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  4.773 μs | 0.1246 μs | 0.0824 μs |  2.06 |    0.04 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  2.862 μs | 0.0239 μs | 0.0158 μs |  1.23 |    0.01 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 17.811 μs | 0.1469 μs | 0.0972 μs |  7.68 |    0.06 | 0.2136 |  17.85 KB |        7.85 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  2.217 μs | 0.2136 μs | 0.0117 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  4.087 μs | 0.1894 μs | 0.0104 μs |  1.84 |    0.01 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.099 μs | 0.1545 μs | 0.0085 μs |  1.40 |    0.01 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  4.769 μs | 0.1941 μs | 0.0106 μs |  2.15 |    0.01 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  2.829 μs | 0.4305 μs | 0.0236 μs |  1.28 |    0.01 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 18.008 μs | 3.2045 μs | 0.1757 μs |  8.12 |    0.08 | 0.2136 |  17.85 KB |        7.85 |
