```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  1.818 μs | 0.0432 μs | 0.0257 μs |  1.00 |    0.00 | 0.1545 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  3.408 μs | 0.0434 μs | 0.0227 μs |  1.88 |    0.03 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  2.558 μs | 0.0205 μs | 0.0122 μs |  1.41 |    0.02 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  3.988 μs | 0.0451 μs | 0.0299 μs |  2.19 |    0.03 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  2.356 μs | 0.0202 μs | 0.0120 μs |  1.30 |    0.02 | 0.2022 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 15.318 μs | 0.2316 μs | 0.1532 μs |  8.43 |    0.14 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  2.007 μs | 0.2299 μs | 0.0126 μs |  1.00 |    0.00 | 0.1545 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  3.447 μs | 0.1537 μs | 0.0084 μs |  1.72 |    0.01 | 0.2518 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  2.701 μs | 0.6644 μs | 0.0364 μs |  1.35 |    0.02 | 0.1907 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  4.414 μs | 5.3980 μs | 0.2959 μs |  2.20 |    0.13 | 0.3357 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  2.376 μs | 0.3041 μs | 0.0167 μs |  1.18 |    0.01 | 0.2022 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 15.443 μs | 2.2863 μs | 0.1253 μs |  7.69 |    0.07 | 1.1902 | 0.0610 |  19.66 KB |        7.70 |
