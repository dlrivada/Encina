```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  3.375 μs | 0.0188 μs | 0.0112 μs |  1.00 |    0.00 | 0.0916 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  5.415 μs | 0.0176 μs | 0.0117 μs |  1.60 |    0.01 | 0.1450 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.728 μs | 0.0167 μs | 0.0111 μs |  1.10 |    0.00 | 0.1106 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  6.284 μs | 0.0370 μs | 0.0220 μs |  1.86 |    0.01 | 0.1984 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  3.907 μs | 0.0106 μs | 0.0063 μs |  1.16 |    0.00 | 0.1221 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 21.858 μs | 0.0700 μs | 0.0463 μs |  6.48 |    0.02 | 0.7019 | 0.0305 |  17.85 KB |        7.85 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  3.188 μs | 0.1204 μs | 0.0066 μs |  1.00 |    0.00 | 0.0916 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  5.482 μs | 0.5489 μs | 0.0301 μs |  1.72 |    0.01 | 0.1450 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.780 μs | 0.1109 μs | 0.0061 μs |  1.19 |    0.00 | 0.1068 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  6.632 μs | 1.5292 μs | 0.0838 μs |  2.08 |    0.02 | 0.1984 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  3.997 μs | 0.3814 μs | 0.0209 μs |  1.25 |    0.01 | 0.1221 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 21.760 μs | 0.9000 μs | 0.0493 μs |  6.83 |    0.02 | 0.7019 | 0.0305 |  17.85 KB |        7.85 |
