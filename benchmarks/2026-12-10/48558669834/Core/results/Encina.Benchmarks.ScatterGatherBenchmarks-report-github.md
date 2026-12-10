```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.99GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  3.382 μs | 0.0158 μs | 0.0094 μs |  1.00 |    0.00 | 0.0916 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  5.595 μs | 0.0415 μs | 0.0275 μs |  1.65 |    0.01 | 0.1450 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.769 μs | 0.0378 μs | 0.0250 μs |  1.11 |    0.01 | 0.1068 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  6.275 μs | 0.0290 μs | 0.0192 μs |  1.86 |    0.01 | 0.1984 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  3.894 μs | 0.0357 μs | 0.0236 μs |  1.15 |    0.01 | 0.1221 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 23.610 μs | 0.1891 μs | 0.1251 μs |  6.98 |    0.04 | 0.7019 | 0.0305 |  17.85 KB |        7.85 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  3.179 μs | 0.1332 μs | 0.0073 μs |  1.00 |    0.00 | 0.0916 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  5.526 μs | 0.1280 μs | 0.0070 μs |  1.74 |    0.00 | 0.1450 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.851 μs | 0.5217 μs | 0.0286 μs |  1.21 |    0.01 | 0.1068 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  6.576 μs | 0.2258 μs | 0.0124 μs |  2.07 |    0.01 | 0.1984 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  3.951 μs | 0.1837 μs | 0.0101 μs |  1.24 |    0.00 | 0.1221 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 22.039 μs | 1.6018 μs | 0.0878 μs |  6.93 |    0.03 | 0.7019 | 0.0305 |  17.85 KB |        7.85 |
