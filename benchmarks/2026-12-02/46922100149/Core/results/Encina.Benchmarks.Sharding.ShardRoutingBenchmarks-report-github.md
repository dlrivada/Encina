```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.91 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.461 μs** | **139.338 μs** |  **7.638 μs** |  **2.624 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  9.294 μs | 222.181 μs | 12.179 μs |  2.903 μs |  3.45 |    5.27 |    3 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  6.570 μs | 144.974 μs |  7.947 μs |  2.415 μs |  2.44 |    3.50 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 10.051 μs | 237.665 μs | 13.027 μs |  2.737 μs |  3.73 |    5.66 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.495 μs | 145.546 μs |  7.978 μs |  8.901 μs |  3.89 |    4.11 |    5 |     408 B |        7.29 |
| GetAllShardIds                   | 3          | 11.708 μs | 242.943 μs | 13.317 μs |  5.204 μs |  4.34 |    5.96 |    5 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  7.426 μs | 169.968 μs |  9.316 μs |  2.709 μs |  2.75 |    4.07 |    1 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  7.846 μs | 152.861 μs |  8.379 μs |  3.749 μs |  2.91 |    3.82 |    2 |     144 B |        2.57 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.848 μs** |  **96.620 μs** |  **5.296 μs** |  **4.457 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.144 μs | 133.175 μs |  7.300 μs |  2.253 μs |  1.26 |    1.58 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  6.153 μs | 105.316 μs |  5.773 μs |  3.242 μs |  1.27 |    1.31 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  7.991 μs | 115.632 μs |  6.338 μs |  5.255 μs |  1.64 |    1.50 |    3 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  9.353 μs | 102.804 μs |  5.635 μs |  6.567 μs |  1.92 |    1.48 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  9.254 μs | 108.808 μs |  5.964 μs | 11.432 μs |  1.90 |    1.52 |    3 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  7.140 μs |  99.809 μs |  5.471 μs |  4.807 μs |  1.47 |    1.31 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  9.371 μs | 114.906 μs |  6.298 μs |  6.997 μs |  1.93 |    1.58 |    4 |     144 B |        2.57 |
