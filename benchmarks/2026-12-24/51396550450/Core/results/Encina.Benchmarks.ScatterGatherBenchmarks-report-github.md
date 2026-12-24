```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  2.996 μs | 0.0223 μs | 0.0133 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  5.356 μs | 0.0424 μs | 0.0252 μs |  1.79 |    0.01 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.997 μs | 0.0772 μs | 0.0510 μs |  1.33 |    0.02 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  6.277 μs | 0.0457 μs | 0.0302 μs |  2.09 |    0.01 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  3.800 μs | 0.0376 μs | 0.0249 μs |  1.27 |    0.01 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 22.508 μs | 0.0804 μs | 0.0532 μs |  7.51 |    0.04 | 0.2136 |  17.85 KB |        7.85 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  2.991 μs | 0.9196 μs | 0.0504 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  5.260 μs | 0.9812 μs | 0.0538 μs |  1.76 |    0.03 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.937 μs | 0.7252 μs | 0.0398 μs |  1.32 |    0.02 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  6.054 μs | 0.1815 μs | 0.0099 μs |  2.02 |    0.03 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  3.655 μs | 0.4972 μs | 0.0273 μs |  1.22 |    0.02 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 22.360 μs | 1.0813 μs | 0.0593 μs |  7.48 |    0.11 | 0.2136 |  17.85 KB |        7.85 |
