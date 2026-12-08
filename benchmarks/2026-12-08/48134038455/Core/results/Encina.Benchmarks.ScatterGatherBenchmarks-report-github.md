```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.09 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  2.347 μs | 0.0057 μs | 0.0034 μs |  1.00 |    0.00 | 0.0305 |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  4.407 μs | 0.1237 μs | 0.0818 μs |  1.88 |    0.03 | 0.0458 |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.406 μs | 0.0401 μs | 0.0265 μs |  1.45 |    0.01 | 0.0381 |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  5.333 μs | 0.0166 μs | 0.0110 μs |  2.27 |    0.01 | 0.0610 |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  3.084 μs | 0.0239 μs | 0.0158 μs |  1.31 |    0.01 | 0.0381 |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 19.999 μs | 0.1083 μs | 0.0716 μs |  8.52 |    0.03 | 0.2136 |  19.66 KB |        7.70 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  2.438 μs | 0.2186 μs | 0.0120 μs |  1.00 |    0.00 | 0.0305 |   2.55 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  4.528 μs | 0.3593 μs | 0.0197 μs |  1.86 |    0.01 | 0.0458 |   4.13 KB |        1.62 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.420 μs | 0.2567 μs | 0.0141 μs |  1.40 |    0.01 | 0.0381 |   3.14 KB |        1.23 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  5.383 μs | 0.0428 μs | 0.0023 μs |  2.21 |    0.01 | 0.0610 |   5.49 KB |        2.15 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  3.107 μs | 0.2157 μs | 0.0118 μs |  1.27 |    0.01 | 0.0381 |   3.36 KB |        1.31 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 20.008 μs | 0.8395 μs | 0.0460 μs |  8.21 |    0.04 | 0.2136 |  19.66 KB |        7.70 |
