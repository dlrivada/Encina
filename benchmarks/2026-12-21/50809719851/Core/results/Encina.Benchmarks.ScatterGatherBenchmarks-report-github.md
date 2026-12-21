```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.44GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  1.676 μs |  0.0169 μs | 0.0112 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  3.159 μs |  0.0663 μs | 0.0439 μs |  1.88 |    0.03 | 0.2251 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  2.341 μs |  0.0751 μs | 0.0497 μs |  1.40 |    0.03 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  3.802 μs |  0.0572 μs | 0.0340 μs |  2.27 |    0.02 | 0.3014 | 0.0038 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  2.197 μs |  0.0619 μs | 0.0409 μs |  1.31 |    0.02 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 13.960 μs |  0.2027 μs | 0.1341 μs |  8.33 |    0.09 | 1.0834 | 0.0458 |  17.85 KB |        7.85 |
|                            |            |                |             |           |            |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  1.686 μs |  0.1970 μs | 0.0108 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  3.168 μs |  0.3377 μs | 0.0185 μs |  1.88 |    0.01 | 0.2251 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  2.349 μs |  0.6683 μs | 0.0366 μs |  1.39 |    0.02 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  3.785 μs |  0.0405 μs | 0.0022 μs |  2.25 |    0.01 | 0.3014 | 0.0038 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  3.098 μs | 13.7881 μs | 0.7558 μs |  1.84 |    0.39 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 13.344 μs |  2.1038 μs | 0.1153 μs |  7.92 |    0.07 | 1.0834 | 0.0458 |  17.85 KB |        7.85 |
