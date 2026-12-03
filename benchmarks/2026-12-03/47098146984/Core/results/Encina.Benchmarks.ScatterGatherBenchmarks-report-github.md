```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.08 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  2.498 μs | 0.0133 μs | 0.0088 μs |  1.00 |    0.00 | 0.0305 |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  4.520 μs | 0.0271 μs | 0.0179 μs |  1.81 |    0.01 | 0.0458 |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.475 μs | 0.0141 μs | 0.0084 μs |  1.39 |    0.01 | 0.0381 |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  5.381 μs | 0.0260 μs | 0.0155 μs |  2.15 |    0.01 | 0.0610 |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  3.205 μs | 0.0202 μs | 0.0133 μs |  1.28 |    0.01 | 0.0381 |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 20.440 μs | 0.0939 μs | 0.0621 μs |  8.18 |    0.04 | 0.2136 |  19.66 KB |        7.70 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  2.433 μs | 0.0780 μs | 0.0043 μs |  1.00 |    0.00 | 0.0305 |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  4.534 μs | 0.0738 μs | 0.0040 μs |  1.86 |    0.00 | 0.0458 |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.491 μs | 0.1762 μs | 0.0097 μs |  1.43 |    0.00 | 0.0381 |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  5.427 μs | 0.1194 μs | 0.0065 μs |  2.23 |    0.00 | 0.0610 |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  3.159 μs | 0.0597 μs | 0.0033 μs |  1.30 |    0.00 | 0.0381 |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 20.550 μs | 1.1196 μs | 0.0614 μs |  8.44 |    0.03 | 0.2136 |  19.66 KB |        7.70 |
