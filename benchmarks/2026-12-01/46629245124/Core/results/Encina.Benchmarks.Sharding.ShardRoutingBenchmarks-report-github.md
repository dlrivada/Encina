```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **8.289 μs** | **174.495 μs** |  **9.565 μs** |  **3.645 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  9.020 μs | 216.758 μs | 11.881 μs |  2.493 μs |  2.54 |    3.94 |    2 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  8.613 μs | 181.147 μs |  9.929 μs |  3.445 μs |  2.42 |    3.40 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 14.522 μs | 315.773 μs | 17.309 μs |  5.248 μs |  4.08 |    5.87 |    3 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 11.220 μs | 172.758 μs |  9.469 μs |  6.490 μs |  3.15 |    3.59 |    3 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  7.301 μs | 146.077 μs |  8.007 μs |  3.245 μs |  2.05 |    2.78 |    1 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  7.811 μs | 156.409 μs |  8.573 μs |  3.135 μs |  2.20 |    2.97 |    1 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          | 13.674 μs | 252.437 μs | 13.837 μs |  7.091 μs |  3.84 |    4.91 |    3 |     144 B |        2.57 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **10.278 μs** | **179.540 μs** |  **9.841 μs** |  **5.338 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  7.384 μs | 114.672 μs |  6.286 μs |  3.856 μs |  1.21 |    1.22 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  7.875 μs | 128.346 μs |  7.035 μs |  4.056 μs |  1.29 |    1.35 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  9.144 μs | 127.114 μs |  6.968 μs |  5.769 μs |  1.50 |    1.41 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 13.887 μs | 149.823 μs |  8.212 μs | 10.215 μs |  2.27 |    1.85 |    3 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  8.776 μs | 132.769 μs |  7.278 μs |  5.007 μs |  1.44 |    1.43 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  8.673 μs | 129.632 μs |  7.106 μs |  5.107 μs |  1.42 |    1.40 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         | 13.226 μs | 186.751 μs | 10.236 μs |  7.912 μs |  2.16 |    2.06 |    3 |     144 B |        2.57 |
