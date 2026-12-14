```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.05 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  2.979 μs | 0.0384 μs | 0.0254 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  5.365 μs | 0.0355 μs | 0.0211 μs |  1.80 |    0.02 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  4.033 μs | 0.0404 μs | 0.0267 μs |  1.35 |    0.01 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  6.040 μs | 0.0253 μs | 0.0133 μs |  2.03 |    0.02 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  3.761 μs | 0.0584 μs | 0.0387 μs |  1.26 |    0.02 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 22.456 μs | 0.0948 μs | 0.0627 μs |  7.54 |    0.06 | 0.2136 |  17.85 KB |        7.85 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  2.928 μs | 0.2093 μs | 0.0115 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  5.376 μs | 0.9204 μs | 0.0504 μs |  1.84 |    0.02 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.909 μs | 0.2808 μs | 0.0154 μs |  1.33 |    0.01 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  6.116 μs | 0.8391 μs | 0.0460 μs |  2.09 |    0.02 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  3.734 μs | 0.5825 μs | 0.0319 μs |  1.28 |    0.01 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 22.461 μs | 1.9410 μs | 0.1064 μs |  7.67 |    0.04 | 0.2136 |  17.85 KB |        7.85 |
