```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.44GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.23 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                     | Job        | IterationCount | LaunchCount | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     |  2.349 μs | 0.0242 μs | 0.0160 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     |  4.222 μs | 0.0273 μs | 0.0162 μs |  1.80 |    0.01 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     |  3.169 μs | 0.0078 μs | 0.0052 μs |  1.35 |    0.01 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     |  4.809 μs | 0.0333 μs | 0.0220 μs |  2.05 |    0.02 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     |  2.981 μs | 0.0142 μs | 0.0094 μs |  1.27 |    0.01 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 18.293 μs | 0.0297 μs | 0.0196 μs |  7.79 |    0.05 | 0.2136 |  17.85 KB |        7.85 |
|                            |            |                |             |           |           |           |       |         |        |           |             |
| SingleHandler              | ShortRun   | 3              | 1           |  2.314 μs | 0.3585 μs | 0.0197 μs |  1.00 |    0.00 | 0.0267 |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | ShortRun   | 3              | 1           |  4.176 μs | 0.1087 μs | 0.0060 μs |  1.80 |    0.01 | 0.0381 |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | ShortRun   | 3              | 1           |  3.098 μs | 0.1425 μs | 0.0078 μs |  1.34 |    0.01 | 0.0305 |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | ShortRun   | 3              | 1           |  4.827 μs | 0.0870 μs | 0.0048 μs |  2.09 |    0.02 | 0.0534 |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | ShortRun   | 3              | 1           |  2.853 μs | 0.0667 μs | 0.0037 μs |  1.23 |    0.01 | 0.0343 |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | ShortRun   | 3              | 1           | 18.196 μs | 0.3445 μs | 0.0189 μs |  7.86 |    0.06 | 0.2136 |  17.85 KB |        7.85 |
