```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.91GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     | 3           |  2.911 μs | 0.0114 μs | 0.0059 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     | 3           |  5.161 μs | 0.0289 μs | 0.0151 μs |  1.77 |    0.01 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     | 3           |  3.843 μs | 0.0064 μs | 0.0033 μs |  1.32 |    0.00 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     | 3           |  5.898 μs | 0.0200 μs | 0.0105 μs |  2.03 |    0.01 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     | 3           |  3.766 μs | 0.0474 μs | 0.0314 μs |  1.29 |    0.01 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 3           | 22.023 μs | 0.0555 μs | 0.0367 μs |  7.56 |    0.02 | 0.2136 |  17.85 KB |        7.85 |
|                            |            |                |             |             |           |           |           |       |         |        |           |             |
| SingleHandler              | MediumRun  | 15             | 2           | 10          |  2.834 μs | 0.0210 μs | 0.0301 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | MediumRun  | 15             | 2           | 10          |  5.089 μs | 0.0149 μs | 0.0214 μs |  1.80 |    0.02 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | MediumRun  | 15             | 2           | 10          |  3.861 μs | 0.0267 μs | 0.0374 μs |  1.36 |    0.02 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | MediumRun  | 15             | 2           | 10          |  5.901 μs | 0.0266 μs | 0.0390 μs |  2.08 |    0.03 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | MediumRun  | 15             | 2           | 10          |  3.573 μs | 0.0286 μs | 0.0420 μs |  1.26 |    0.02 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | MediumRun  | 15             | 2           | 10          | 21.939 μs | 0.0471 μs | 0.0705 μs |  7.74 |    0.08 | 0.2136 |  17.85 KB |        7.85 |
