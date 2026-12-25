```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  2.395 μs | 0.0348 μs | 0.0230 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  4.092 μs | 0.0397 μs | 0.0263 μs |  1.71 |    0.02 | 0.2213 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.118 μs | 0.0162 μs | 0.0107 μs |  1.30 |    0.01 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  5.050 μs | 0.0752 μs | 0.0447 μs |  2.11 |    0.03 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  3.007 μs | 0.0171 μs | 0.0113 μs |  1.26 |    0.01 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 17.360 μs | 0.1089 μs | 0.0648 μs |  7.25 |    0.07 | 1.0681 | 0.0305 |  17.85 KB |        7.85 |
|                            |            |                |             |           |           |           |       |         |        |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  2.426 μs | 0.3022 μs | 0.0166 μs |  1.00 |    0.00 | 0.1373 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  4.142 μs | 0.2770 μs | 0.0152 μs |  1.71 |    0.01 | 0.2213 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.110 μs | 0.2847 μs | 0.0156 μs |  1.28 |    0.01 | 0.1640 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  4.915 μs | 0.5905 μs | 0.0324 μs |  2.03 |    0.02 | 0.2975 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  2.987 μs | 0.2902 μs | 0.0159 μs |  1.23 |    0.01 | 0.1831 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 17.632 μs | 0.9234 μs | 0.0506 μs |  7.27 |    0.05 | 1.0681 | 0.0305 |  17.85 KB |        7.85 |
