```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.09GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                     | Job        | IterationCount | LaunchCount | WarmupCount | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------------- |----------- |--------------- |------------ |------------ |----------:|----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| SingleHandler              | Job-YFEFPZ | 10             | Default     | 3           |  3.343 μs | 0.0144 μs | 0.0095 μs |  3.342 μs |  1.00 |    0.00 | 0.0916 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | Job-YFEFPZ | 10             | Default     | 3           |  5.559 μs | 0.0144 μs | 0.0086 μs |  5.559 μs |  1.66 |    0.01 | 0.1450 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | Job-YFEFPZ | 10             | Default     | 3           |  3.877 μs | 0.0225 μs | 0.0134 μs |  3.878 μs |  1.16 |    0.00 | 0.1068 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | Job-YFEFPZ | 10             | Default     | 3           |  6.134 μs | 0.0628 μs | 0.0374 μs |  6.144 μs |  1.83 |    0.01 | 0.1984 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | Job-YFEFPZ | 10             | Default     | 3           |  3.822 μs | 0.0181 μs | 0.0120 μs |  3.819 μs |  1.14 |    0.00 | 0.1221 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | Job-YFEFPZ | 10             | Default     | 3           | 21.966 μs | 0.1088 μs | 0.0720 μs | 21.945 μs |  6.57 |    0.03 | 0.7019 | 0.0305 |  17.85 KB |        7.85 |
|                            |            |                |             |             |           |           |           |           |       |         |        |        |           |             |
| SingleHandler              | MediumRun  | 15             | 2           | 10          |  3.245 μs | 0.0246 μs | 0.0360 μs |  3.249 μs |  1.00 |    0.00 | 0.0916 |      - |   2.27 KB |        1.00 |
| FiveHandlers_Parallel      | MediumRun  | 15             | 2           | 10          |  5.483 μs | 0.0229 μs | 0.0328 μs |  5.487 μs |  1.69 |    0.02 | 0.1450 |      - |   3.73 KB |        1.64 |
| FiveHandlers_Sequential    | MediumRun  | 15             | 2           | 10          |  3.711 μs | 0.0240 μs | 0.0352 μs |  3.705 μs |  1.14 |    0.02 | 0.1106 |      - |   2.73 KB |        1.20 |
| TenHandlers_Quorum         | MediumRun  | 15             | 2           | 10          |  6.223 μs | 0.0279 μs | 0.0409 μs |  6.224 μs |  1.92 |    0.02 | 0.1984 |      - |   4.93 KB |        2.17 |
| ThreeHandlers_WaitForFirst | MediumRun  | 15             | 2           | 10          |  3.936 μs | 0.0505 μs | 0.0724 μs |  3.971 μs |  1.21 |    0.03 | 0.1221 |      - |   3.02 KB |        1.33 |
| FiftyHandlers_Parallel     | MediumRun  | 15             | 2           | 10          | 22.486 μs | 0.4299 μs | 0.6301 μs | 22.868 μs |  6.93 |    0.21 | 0.7019 | 0.0305 |  17.85 KB |        7.85 |
