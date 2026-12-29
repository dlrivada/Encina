```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.54 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  3.136 μs | 0.0190 μs | 0.0126 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  5.373 μs | 0.0361 μs | 0.0215 μs |  1.71 |    0.01 | 0.2213 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.900 μs | 0.0145 μs | 0.0086 μs |  1.24 |    0.01 | 0.1602 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  6.369 μs | 0.0269 μs | 0.0160 μs |  2.03 |    0.01 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  3.892 μs | 0.0480 μs | 0.0317 μs |  1.24 |    0.01 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 22.502 μs | 0.0933 μs | 0.0555 μs |  7.18 |    0.03 | 1.0681 | 0.0305 |  17.85 KB |        7.85 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  3.085 μs | 0.2140 μs | 0.0117 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  5.445 μs | 0.8999 μs | 0.0493 μs |  1.76 |    0.02 | 0.2213 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.894 μs | 0.3649 μs | 0.0200 μs |  1.26 |    0.01 | 0.1602 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  6.306 μs | 0.3431 μs | 0.0188 μs |  2.04 |    0.01 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  3.900 μs | 0.4791 μs | 0.0263 μs |  1.26 |    0.01 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 21.920 μs | 0.6906 μs | 0.0379 μs |  7.10 |    0.03 | 1.0681 | 0.0305 |  17.85 KB |        7.85 |
