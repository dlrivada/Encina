```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.39 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  3.526 μs | 0.0228 μs | 0.0151 μs |  1.00 |    0.00 | 0.1030 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  5.889 μs | 0.0134 μs | 0.0080 μs |  1.67 |    0.01 | 0.1678 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  4.435 μs | 0.0153 μs | 0.0091 μs |  1.26 |    0.01 | 0.1221 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  7.117 μs | 0.0269 μs | 0.0160 μs |  2.02 |    0.01 | 0.2213 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  4.327 μs | 0.0609 μs | 0.0403 μs |  1.23 |    0.01 | 0.1297 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 24.586 μs | 0.2016 μs | 0.1334 μs |  6.97 |    0.05 | 0.7935 | 0.0305 |  19.66 KB |        7.70 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  3.528 μs | 1.0707 μs | 0.0587 μs |  1.00 |    0.00 | 0.1030 |      - |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  6.077 μs | 0.2473 μs | 0.0136 μs |  1.72 |    0.02 | 0.1678 |      - |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  4.373 μs | 0.0294 μs | 0.0016 μs |  1.24 |    0.02 | 0.1221 |      - |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  7.129 μs | 0.6358 μs | 0.0348 μs |  2.02 |    0.03 | 0.2213 |      - |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  4.406 μs | 0.5717 μs | 0.0313 μs |  1.25 |    0.02 | 0.1297 |      - |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 25.677 μs | 3.8700 μs | 0.2121 μs |  7.28 |    0.12 | 0.7935 | 0.0305 |  19.66 KB |        7.70 |
