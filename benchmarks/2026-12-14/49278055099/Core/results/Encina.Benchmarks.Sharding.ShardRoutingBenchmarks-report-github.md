```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **10.916 μs** | **251.045 μs** | **13.761 μs** | **3.345 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.422 μs | 179.204 μs |  9.823 μs | 2.074 μs |  1.78 |    2.66 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.591 μs | 173.775 μs |  9.525 μs | 2.544 μs |  1.82 |    2.61 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 10.759 μs | 199.768 μs | 10.950 μs | 5.308 μs |  2.58 |    3.16 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.856 μs | 181.686 μs |  9.959 μs | 5.858 μs |  2.61 |    2.97 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 10.232 μs | 225.034 μs | 12.335 μs | 3.556 μs |  2.46 |    3.41 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 10.255 μs | 228.566 μs | 12.528 μs | 3.375 μs |  2.46 |    3.45 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 10.776 μs | 184.375 μs | 10.106 μs | 5.819 μs |  2.59 |    2.99 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.494 μs** | **134.519 μs** |  **7.373 μs** | **3.495 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 11.698 μs | 252.413 μs | 13.836 μs | 4.457 μs |  2.67 |    3.41 |    3 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 10.486 μs | 177.879 μs |  9.750 μs | 5.018 μs |  2.39 |    2.54 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 10.603 μs | 162.434 μs |  8.904 μs | 5.909 μs |  2.42 |    2.39 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 17.012 μs | 284.846 μs | 15.613 μs | 9.174 μs |  3.88 |    4.08 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  8.246 μs | 154.027 μs |  8.443 μs | 3.886 μs |  1.88 |    2.15 |    1 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.616 μs | 147.898 μs |  8.107 μs | 4.707 μs |  1.96 |    2.10 |    1 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 10.022 μs | 161.423 μs |  8.848 μs | 5.589 μs |  2.28 |    2.34 |    2 |     200 B |        1.79 |
