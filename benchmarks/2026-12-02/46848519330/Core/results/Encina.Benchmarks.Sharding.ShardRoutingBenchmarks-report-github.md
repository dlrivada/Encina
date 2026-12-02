```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.163 μs** | **127.606 μs** |  **6.995 μs** |  **2.701 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.919 μs | 141.325 μs |  7.746 μs |  1.783 μs |  2.12 |    3.21 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  7.954 μs | 193.830 μs | 10.624 μs |  2.298 μs |  2.85 |    4.38 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 12.338 μs | 292.382 μs | 16.026 μs |  3.998 μs |  4.43 |    6.65 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.639 μs | 145.318 μs |  7.965 μs |  5.396 μs |  3.46 |    3.77 |    3 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  7.379 μs | 162.929 μs |  8.931 μs |  2.658 μs |  2.65 |    3.76 |    2 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  8.412 μs | 166.642 μs |  9.134 μs |  4.121 μs |  3.02 |    3.95 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  9.286 μs | 185.447 μs | 10.165 μs |  4.654 μs |  3.33 |    4.39 |    3 |     144 B |        2.57 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.082 μs** |  **97.380 μs** |  **5.338 μs** |  **3.152 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.077 μs |  93.768 μs |  5.140 μs |  2.572 μs |  1.27 |    1.39 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  5.957 μs |  99.411 μs |  5.449 μs |  3.335 μs |  1.49 |    1.51 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  7.451 μs | 111.513 μs |  6.112 μs |  4.553 μs |  1.86 |    1.75 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  8.885 μs |  87.826 μs |  4.814 μs |  6.396 μs |  2.22 |    1.61 |    5 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  6.651 μs | 111.307 μs |  6.101 μs |  3.844 μs |  1.66 |    1.69 |    3 |     480 B |        8.57 |
| GetShardConnectionString         | 50         | 12.094 μs | 115.615 μs |  6.337 μs | 15.417 μs |  3.02 |    2.16 |    6 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  8.280 μs | 101.180 μs |  5.546 μs |  5.671 μs |  2.07 |    1.70 |    5 |     144 B |        2.57 |
