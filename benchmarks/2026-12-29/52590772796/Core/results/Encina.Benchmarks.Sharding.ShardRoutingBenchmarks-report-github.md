```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **10.707 μs** | **209.368 μs** | **11.476 μs** | **4.348 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.911 μs | 173.834 μs |  9.528 μs | 2.796 μs |  1.41 |    1.86 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  8.419 μs | 153.670 μs |  8.423 μs | 3.707 μs |  1.50 |    1.71 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.331 μs | 160.096 μs |  8.775 μs | 4.930 μs |  1.66 |    1.82 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 12.343 μs | 226.766 μs | 12.430 μs | 5.520 μs |  2.20 |    2.53 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  9.621 μs | 176.851 μs |  9.694 μs | 4.338 μs |  1.71 |    1.97 |    3 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 10.156 μs | 181.032 μs |  9.923 μs | 4.659 μs |  1.81 |    2.03 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 10.767 μs | 171.731 μs |  9.413 μs | 5.851 μs |  1.92 |    1.99 |    4 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **9.100 μs** | **137.942 μs** |  **7.561 μs** | **5.450 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  7.995 μs | 167.163 μs |  9.163 μs | 2.765 μs |  1.30 |    1.58 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 10.115 μs | 212.353 μs | 11.640 μs | 3.586 μs |  1.64 |    2.01 |    3 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 16.177 μs | 404.024 μs | 22.146 μs | 3.536 μs |  2.62 |    3.72 |    6 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 14.387 μs | 154.657 μs |  8.477 μs | 9.888 μs |  2.33 |    1.79 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  9.060 μs | 147.010 μs |  8.058 μs | 4.508 μs |  1.47 |    1.47 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 12.089 μs | 206.632 μs | 11.326 μs | 6.572 μs |  1.96 |    2.04 |    4 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 12.069 μs | 148.581 μs |  8.144 μs | 7.804 μs |  1.96 |    1.63 |    4 |     200 B |        1.79 |
