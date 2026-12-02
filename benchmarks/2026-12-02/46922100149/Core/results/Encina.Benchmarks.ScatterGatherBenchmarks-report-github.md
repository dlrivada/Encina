```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  2.765 μs | 0.0250 μs | 0.0165 μs |  1.00 |    0.00 | 0.1526 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  4.724 μs | 0.0541 μs | 0.0358 μs |  1.71 |    0.02 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.670 μs | 0.0700 μs | 0.0417 μs |  1.33 |    0.02 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  5.712 μs | 0.0353 μs | 0.0210 μs |  2.07 |    0.01 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  3.406 μs | 0.0213 μs | 0.0141 μs |  1.23 |    0.01 | 0.2022 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 19.831 μs | 0.1510 μs | 0.0999 μs |  7.17 |    0.05 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  2.794 μs | 0.2259 μs | 0.0124 μs |  1.00 |    0.00 | 0.1526 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  4.601 μs | 0.2314 μs | 0.0127 μs |  1.65 |    0.01 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.612 μs | 0.2422 μs | 0.0133 μs |  1.29 |    0.01 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  5.846 μs | 1.7357 μs | 0.0951 μs |  2.09 |    0.03 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  3.522 μs | 0.4786 μs | 0.0262 μs |  1.26 |    0.01 | 0.2022 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 20.185 μs | 2.5658 μs | 0.1406 μs |  7.22 |    0.05 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
