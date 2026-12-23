```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.884 μs** | **145.468 μs** |  **7.974 μs** | **2.574 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.971 μs | 176.419 μs |  9.670 μs | 1.783 μs |  2.21 |    3.38 |    3 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  6.276 μs | 138.994 μs |  7.619 μs | 2.013 μs |  1.99 |    2.73 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.361 μs | 221.462 μs | 12.139 μs | 2.875 μs |  2.97 |    4.29 |    6 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.441 μs | 165.447 μs |  9.069 μs | 4.937 μs |  3.00 |    3.44 |    7 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  7.325 μs | 143.966 μs |  7.891 μs | 3.175 μs |  2.33 |    2.90 |    4 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  6.707 μs | 141.040 μs |  7.731 μs | 2.624 μs |  2.13 |    2.80 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  8.630 μs | 150.585 μs |  8.254 μs | 4.457 μs |  2.74 |    3.14 |    5 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.463 μs** | **118.308 μs** |  **6.485 μs** | **3.054 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  7.375 μs | 162.817 μs |  8.925 μs | 2.434 μs |  2.01 |    2.65 |    2 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  5.522 μs | 116.243 μs |  6.372 μs | 2.163 μs |  1.50 |    1.91 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.879 μs | 155.505 μs |  8.524 μs | 3.565 μs |  2.15 |    2.59 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 10.419 μs | 149.144 μs |  8.175 μs | 6.069 μs |  2.84 |    2.72 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  5.592 μs | 110.555 μs |  6.060 μs | 2.154 μs |  1.52 |    1.84 |    1 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  6.867 μs | 137.488 μs |  7.536 μs | 2.774 μs |  1.87 |    2.28 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  7.812 μs | 114.131 μs |  6.256 μs | 4.707 μs |  2.13 |    2.07 |    3 |     200 B |        1.79 |
