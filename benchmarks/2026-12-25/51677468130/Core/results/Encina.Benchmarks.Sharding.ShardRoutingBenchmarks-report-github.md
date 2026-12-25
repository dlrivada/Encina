```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                           | ShardCount | Mean      | Error    | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|---------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **9.307 μs** | **6.477 μs** | **9.695 μs** | **2.885 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.542 μs | 4.681 μs | 7.007 μs | 1.819 μs |  1.66 |    2.28 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.103 μs | 4.892 μs | 7.322 μs | 2.139 μs |  1.80 |    2.40 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  8.147 μs | 4.966 μs | 7.433 μs | 3.161 μs |  2.06 |    2.51 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.117 μs | 4.742 μs | 7.098 μs | 4.353 μs |  2.31 |    2.51 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  7.631 μs | 4.836 μs | 7.239 μs | 2.821 μs |  1.93 |    2.42 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  7.659 μs | 4.915 μs | 7.357 μs | 2.650 μs |  1.94 |    2.45 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  9.537 μs | 5.035 μs | 7.536 μs | 4.353 μs |  2.42 |    2.65 |    5 |     200 B |        1.79 |
|                                  |            |           |          |          |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.599 μs** | **4.383 μs** | **6.560 μs** | **3.121 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.799 μs | 4.089 μs | 5.993 μs | 1.984 μs |  1.37 |    1.74 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.281 μs | 4.055 μs | 5.944 μs | 2.434 μs |  1.49 |    1.75 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.743 μs | 4.939 μs | 7.239 μs | 3.266 μs |  1.83 |    2.14 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 10.390 μs | 4.567 μs | 6.836 μs | 5.835 μs |  2.46 |    2.23 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  6.885 μs | 3.899 μs | 5.836 μs | 2.910 μs |  1.63 |    1.77 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  7.479 μs | 4.047 μs | 6.058 μs | 3.426 μs |  1.77 |    1.85 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.911 μs | 5.481 μs | 8.204 μs | 4.713 μs |  2.35 |    2.50 |    3 |     200 B |        1.79 |
