```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.703 μs** | **138.710 μs** | **7.603 μs** | **2.663 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.805 μs | 135.675 μs | 7.437 μs | 1.892 μs |  1.83 |    2.62 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  6.717 μs | 150.032 μs | 8.224 μs | 2.324 μs |  2.12 |    2.92 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  7.190 μs | 147.648 μs | 8.093 μs | 2.924 μs |  2.27 |    2.93 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  8.556 μs | 139.275 μs | 7.634 μs | 4.437 μs |  2.70 |    2.95 |    3 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  6.780 μs | 139.936 μs | 7.670 μs | 2.573 μs |  2.14 |    2.77 |    2 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  6.767 μs | 138.150 μs | 7.572 μs | 2.714 μs |  2.14 |    2.75 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  8.529 μs | 149.882 μs | 8.216 μs | 4.436 μs |  2.69 |    3.10 |    3 |     144 B |        2.57 |
|                                  |            |           |            |          |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.668 μs** | **151.546 μs** | **8.307 μs** | **3.335 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.101 μs | 106.880 μs | 5.858 μs | 2.003 μs |  1.31 |    1.70 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  5.311 μs | 105.235 μs | 5.768 μs | 2.173 μs |  1.36 |    1.70 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  8.012 μs | 146.247 μs | 8.016 μs | 3.816 μs |  2.06 |    2.41 |    3 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 10.199 μs | 152.891 μs | 8.380 μs | 5.859 μs |  2.62 |    2.68 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  6.045 μs | 107.035 μs | 5.867 μs | 2.784 μs |  1.55 |    1.78 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  6.280 μs | 114.262 μs | 6.263 μs | 3.025 μs |  1.61 |    1.89 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  7.211 μs | 109.409 μs | 5.997 μs | 3.966 μs |  1.85 |    1.91 |    3 |     144 B |        2.57 |
