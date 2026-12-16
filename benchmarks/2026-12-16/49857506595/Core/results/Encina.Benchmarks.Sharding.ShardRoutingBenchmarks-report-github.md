```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **10.135 μs** | **228.040 μs** | **12.500 μs** |  **3.145 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.925 μs | 191.731 μs | 10.509 μs |  2.484 μs |  1.93 |    2.85 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  8.225 μs | 195.765 μs | 10.731 μs |  2.364 μs |  2.00 |    2.92 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.471 μs | 197.677 μs | 10.835 μs |  3.825 μs |  2.30 |    3.03 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 11.493 μs | 207.428 μs | 11.370 μs |  5.658 μs |  2.80 |    3.30 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  9.768 μs | 209.922 μs | 11.507 μs |  3.916 μs |  2.38 |    3.20 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 11.180 μs | 263.903 μs | 14.465 μs |  3.065 μs |  2.72 |    3.94 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 12.091 μs | 195.502 μs | 10.716 μs |  7.071 μs |  2.94 |    3.22 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **8.900 μs** | **150.207 μs** |  **8.233 μs** |  **4.517 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  9.220 μs | 212.241 μs | 11.634 μs |  2.624 μs |  1.66 |    2.21 |    2 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  9.237 μs | 192.177 μs | 10.534 μs |  3.755 μs |  1.66 |    2.04 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 10.936 μs | 185.462 μs | 10.166 μs |  5.529 μs |  1.97 |    2.06 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 16.087 μs | 206.012 μs | 11.292 μs | 10.616 μs |  2.90 |    2.50 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  9.334 μs | 170.224 μs |  9.331 μs |  4.847 μs |  1.68 |    1.86 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  9.521 μs | 172.892 μs |  9.477 μs |  4.807 μs |  1.71 |    1.89 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 12.128 μs | 177.763 μs |  9.744 μs |  7.582 μs |  2.18 |    2.06 |    3 |     200 B |        1.79 |
