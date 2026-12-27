```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.69 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                           | ShardCount | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|---------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **4.194 μs** | **2.696 μs** | **3.780 μs** | **2.197 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 4.400 μs | 3.732 μs | 5.353 μs | 1.980 μs |  1.68 |    2.36 |    2 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 4.879 μs | 3.082 μs | 4.613 μs | 2.300 μs |  1.86 |    2.11 |    3 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 4.836 μs | 3.026 μs | 4.340 μs | 2.802 μs |  1.84 |    2.00 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 6.367 μs | 3.147 μs | 4.710 μs | 3.692 μs |  2.43 |    2.27 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 5.021 μs | 3.229 μs | 4.733 μs | 2.446 μs |  1.91 |    2.16 |    3 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 5.428 μs | 4.086 μs | 6.115 μs | 2.026 μs |  2.07 |    2.72 |    4 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 5.211 μs | 3.037 μs | 4.451 μs | 3.144 μs |  1.99 |    2.07 |    3 |     200 B |        1.79 |
|                                  |            |          |          |          |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **5.997 μs** | **2.936 μs** | **4.394 μs** | **3.135 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 4.744 μs | 2.936 μs | 4.394 μs | 1.858 μs |  1.18 |    1.33 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 4.859 μs | 2.560 μs | 3.832 μs | 2.558 μs |  1.21 |    1.20 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 5.615 μs | 2.511 μs | 3.758 μs | 3.343 μs |  1.40 |    1.23 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 7.651 μs | 2.680 μs | 4.012 μs | 5.312 μs |  1.90 |    1.44 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 4.804 μs | 2.636 μs | 3.863 μs | 2.549 μs |  1.20 |    1.20 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 6.189 μs | 2.968 μs | 4.443 μs | 3.383 μs |  1.54 |    1.43 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 6.855 μs | 2.647 μs | 3.962 μs | 4.553 μs |  1.71 |    1.36 |    4 |     200 B |        1.79 |
