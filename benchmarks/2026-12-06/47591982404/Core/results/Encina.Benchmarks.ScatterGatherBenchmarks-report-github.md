```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     | 3           |  3.203 μs | 0.0184 μs | 0.0109 μs |  1.00 |    0.00 | 0.0305 |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     | 3           |  5.841 μs | 0.0275 μs | 0.0164 μs |  1.82 |    0.01 | 0.0458 |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     | 3           |  4.418 μs | 0.0364 μs | 0.0241 μs |  1.38 |    0.01 | 0.0381 |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     | 3           |  6.777 μs | 0.0307 μs | 0.0203 μs |  2.12 |    0.01 | 0.0610 |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     | 3           |  4.111 μs | 0.0304 μs | 0.0201 μs |  1.28 |    0.01 | 0.0381 |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 3           | 25.397 μs | 0.1041 μs | 0.0688 μs |  7.93 |    0.03 | 0.2136 |  19.66 KB |        7.70 |
|                            |            |                |             |             |           |           |           |       |         |        |           |             |
| SingleHandler              | MediumRun  | 15             | 2           | 10          |  3.199 μs | 0.0170 μs | 0.0244 μs |  1.00 |    0.00 | 0.0305 |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | MediumRun  | 15             | 2           | 10          |  5.773 μs | 0.0176 μs | 0.0253 μs |  1.80 |    0.02 | 0.0458 |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | MediumRun  | 15             | 2           | 10          |  4.437 μs | 0.0432 μs | 0.0646 μs |  1.39 |    0.02 | 0.0381 |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | MediumRun  | 15             | 2           | 10          |  6.780 μs | 0.0203 μs | 0.0303 μs |  2.12 |    0.02 | 0.0610 |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | MediumRun  | 15             | 2           | 10          |  4.011 μs | 0.0206 μs | 0.0289 μs |  1.25 |    0.01 | 0.0381 |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | MediumRun  | 15             | 2           | 10          | 25.213 μs | 0.0903 μs | 0.1266 μs |  7.88 |    0.07 | 0.2136 |  19.66 KB |        7.70 |
