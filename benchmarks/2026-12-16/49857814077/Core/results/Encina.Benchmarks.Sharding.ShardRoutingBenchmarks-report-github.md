```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **6.346 μs** | **133.943 μs** | **7.342 μs** | **2.253 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 5.538 μs | 132.043 μs | 7.238 μs | 1.622 μs |  1.88 |    2.71 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 5.966 μs | 134.487 μs | 7.372 μs | 1.983 μs |  2.03 |    2.79 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 6.974 μs | 141.643 μs | 7.764 μs | 2.744 μs |  2.37 |    3.00 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 8.382 μs | 134.329 μs | 7.363 μs | 4.476 μs |  2.85 |    3.04 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 7.541 μs | 165.231 μs | 9.057 μs | 2.503 μs |  2.57 |    3.45 |    3 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 6.787 μs | 139.949 μs | 7.671 μs | 2.754 μs |  2.31 |    2.96 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 7.855 μs | 133.185 μs | 7.300 μs | 3.756 μs |  2.67 |    2.96 |    4 |     200 B |        1.79 |
|                                  |            |          |            |          |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **8.145 μs** | **171.500 μs** | **9.401 μs** | **2.904 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 4.780 μs | 101.322 μs | 5.554 μs | 1.843 μs |  1.26 |    1.65 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 5.321 μs | 118.336 μs | 6.486 μs | 1.722 μs |  1.40 |    1.91 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 6.513 μs | 107.965 μs | 5.918 μs | 3.515 μs |  1.72 |    1.87 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 9.534 μs | 118.370 μs | 6.488 μs | 5.798 μs |  2.52 |    2.29 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 7.144 μs | 113.451 μs | 6.219 μs | 4.066 μs |  1.89 |    2.00 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 7.915 μs | 155.275 μs | 8.511 μs | 3.305 μs |  2.09 |    2.57 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 7.565 μs | 107.135 μs | 5.872 μs | 4.367 μs |  2.00 |    1.96 |    2 |     200 B |        1.79 |
