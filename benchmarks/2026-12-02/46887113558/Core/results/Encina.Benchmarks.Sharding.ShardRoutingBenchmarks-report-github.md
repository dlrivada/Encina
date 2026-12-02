```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **8.222 μs** | **160.432 μs** |  **8.794 μs** | **3.316 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.327 μs | 177.711 μs |  9.741 μs | 1.824 μs |  1.69 |    2.42 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  7.364 μs | 155.032 μs |  8.498 μs | 2.705 μs |  1.70 |    2.17 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  8.923 μs | 155.108 μs |  8.502 μs | 4.649 μs |  2.06 |    2.27 |    3 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.895 μs | 153.756 μs |  8.428 μs | 5.150 μs |  2.28 |    2.33 |    5 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  9.828 μs | 207.092 μs | 11.351 μs | 3.537 μs |  2.27 |    2.89 |    4 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  7.998 μs | 150.018 μs |  8.223 μs | 3.376 μs |  1.85 |    2.15 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  9.588 μs | 151.399 μs |  8.299 μs | 5.260 μs |  2.21 |    2.28 |    3 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.581 μs** | **135.891 μs** |  **7.449 μs** | **3.426 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.986 μs | 137.938 μs |  7.561 μs | 2.946 μs |  1.57 |    1.86 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  6.703 μs | 129.652 μs |  7.107 μs | 2.695 μs |  1.50 |    1.76 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  7.908 μs | 132.765 μs |  7.277 μs | 3.737 μs |  1.77 |    1.86 |    1 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 15.756 μs | 250.841 μs | 13.749 μs | 8.146 μs |  3.53 |    3.57 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 50         | 10.012 μs | 217.445 μs | 11.919 μs | 3.226 μs |  2.24 |    2.88 |    3 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  7.842 μs | 136.839 μs |  7.501 μs | 3.657 μs |  1.76 |    1.90 |    1 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  9.685 μs | 135.423 μs |  7.423 μs | 5.560 μs |  2.17 |    2.01 |    2 |     144 B |        2.57 |
