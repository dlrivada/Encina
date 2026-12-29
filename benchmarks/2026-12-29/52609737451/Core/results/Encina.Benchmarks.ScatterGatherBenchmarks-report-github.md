```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  3.157 μs | 0.0151 μs | 0.0100 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  5.165 μs | 0.0214 μs | 0.0128 μs |  1.64 |    0.01 | 0.2213 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.998 μs | 0.0200 μs | 0.0105 μs |  1.27 |    0.00 | 0.1602 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  6.355 μs | 0.0225 μs | 0.0134 μs |  2.01 |    0.01 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  3.812 μs | 0.0300 μs | 0.0178 μs |  1.21 |    0.01 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 22.825 μs | 0.0985 μs | 0.0652 μs |  7.23 |    0.03 | 1.0681 | 0.0305 |  17.85 KB |        7.85 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  3.026 μs | 0.1912 μs | 0.0105 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  5.260 μs | 1.2034 μs | 0.0660 μs |  1.74 |    0.02 | 0.2213 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  4.055 μs | 0.4007 μs | 0.0220 μs |  1.34 |    0.01 | 0.1602 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  6.292 μs | 0.3369 μs | 0.0185 μs |  2.08 |    0.01 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  3.800 μs | 0.2805 μs | 0.0154 μs |  1.26 |    0.01 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 22.127 μs | 1.2431 μs | 0.0681 μs |  7.31 |    0.03 | 1.0681 | 0.0305 |  17.85 KB |        7.85 |
