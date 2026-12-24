```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  2.382 μs | 0.0086 μs | 0.0057 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  4.197 μs | 0.0221 μs | 0.0146 μs |  1.76 |    0.01 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.144 μs | 0.0116 μs | 0.0077 μs |  1.32 |    0.00 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  4.869 μs | 0.0151 μs | 0.0079 μs |  2.04 |    0.01 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  2.990 μs | 0.0129 μs | 0.0077 μs |  1.25 |    0.00 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 18.211 μs | 0.0619 μs | 0.0409 μs |  7.64 |    0.02 | 0.2136 |  17.85 KB |        7.85 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  2.315 μs | 0.2250 μs | 0.0123 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  4.145 μs | 0.2224 μs | 0.0122 μs |  1.79 |    0.01 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.145 μs | 0.4107 μs | 0.0225 μs |  1.36 |    0.01 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  4.836 μs | 0.2674 μs | 0.0147 μs |  2.09 |    0.01 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  2.888 μs | 0.2458 μs | 0.0135 μs |  1.25 |    0.01 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 18.260 μs | 0.5770 μs | 0.0316 μs |  7.89 |    0.04 | 0.2136 |  17.85 KB |        7.85 |
