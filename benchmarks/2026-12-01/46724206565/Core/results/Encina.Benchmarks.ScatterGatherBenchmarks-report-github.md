```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  3.490 μs | 0.0222 μs | 0.0132 μs |  1.00 |    0.00 | 0.1526 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  6.001 μs | 0.0368 μs | 0.0243 μs |  1.72 |    0.01 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  4.548 μs | 0.0310 μs | 0.0162 μs |  1.30 |    0.01 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  7.343 μs | 0.0595 μs | 0.0394 μs |  2.10 |    0.01 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  4.340 μs | 0.0150 μs | 0.0099 μs |  1.24 |    0.01 | 0.1984 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 25.563 μs | 0.1241 μs | 0.0821 μs |  7.32 |    0.03 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  3.468 μs | 0.6153 μs | 0.0337 μs |  1.00 |    0.00 | 0.1526 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  6.024 μs | 0.4993 μs | 0.0274 μs |  1.74 |    0.02 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  4.688 μs | 0.2678 μs | 0.0147 μs |  1.35 |    0.01 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  7.362 μs | 0.8489 μs | 0.0465 μs |  2.12 |    0.02 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  4.400 μs | 0.2996 μs | 0.0164 μs |  1.27 |    0.01 | 0.1984 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 25.992 μs | 0.6194 μs | 0.0340 μs |  7.50 |    0.06 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
