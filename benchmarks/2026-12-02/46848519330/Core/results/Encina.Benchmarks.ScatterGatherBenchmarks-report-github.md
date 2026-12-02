```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  2.730 μs | 0.0309 μs | 0.0204 μs |  1.00 |    0.00 | 0.1526 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  4.577 μs | 0.0517 μs | 0.0308 μs |  1.68 |    0.02 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.563 μs | 0.0374 μs | 0.0247 μs |  1.30 |    0.01 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  5.732 μs | 0.0559 μs | 0.0370 μs |  2.10 |    0.02 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  3.411 μs | 0.0199 μs | 0.0104 μs |  1.25 |    0.01 | 0.2022 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 19.577 μs | 0.2145 μs | 0.1419 μs |  7.17 |    0.07 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  2.692 μs | 0.3492 μs | 0.0191 μs |  1.00 |    0.00 | 0.1526 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  4.637 μs | 0.9492 μs | 0.0520 μs |  1.72 |    0.02 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.663 μs | 0.7385 μs | 0.0405 μs |  1.36 |    0.02 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  5.568 μs | 1.3635 μs | 0.0747 μs |  2.07 |    0.03 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  3.480 μs | 0.2097 μs | 0.0115 μs |  1.29 |    0.01 | 0.2022 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 20.123 μs | 1.2762 μs | 0.0700 μs |  7.47 |    0.05 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
