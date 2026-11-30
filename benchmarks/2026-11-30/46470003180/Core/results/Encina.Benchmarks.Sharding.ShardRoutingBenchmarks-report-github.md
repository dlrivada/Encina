```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.88GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.97 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **9.139 μs** | **167.066 μs** |  **9.157 μs** | **6.815 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.196 μs | 127.987 μs |  7.015 μs | 2.599 μs |  1.92 |    3.28 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  7.677 μs | 157.802 μs |  8.650 μs | 3.287 μs |  2.38 |    4.05 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  8.612 μs | 202.895 μs | 11.121 μs | 3.439 μs |  2.67 |    4.98 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.993 μs | 169.436 μs |  9.287 μs | 4.902 μs |  3.10 |    4.71 |    3 |     416 B |        7.43 |
| GetAllShardIds                   | 3          |  6.381 μs | 137.750 μs |  7.551 μs | 2.901 μs |  1.98 |    3.48 |    1 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  7.847 μs | 155.710 μs |  8.535 μs | 3.856 μs |  2.43 |    4.05 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          | 11.405 μs | 229.136 μs | 12.560 μs | 4.818 μs |  3.53 |    5.93 |    3 |     152 B |        2.71 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.212 μs** |  **96.961 μs** |  **5.315 μs** | **3.310 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  8.169 μs | 194.774 μs | 10.676 μs | 2.450 μs |  1.96 |    2.64 |    3 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  6.980 μs | 131.773 μs |  7.223 μs | 3.495 μs |  1.67 |    1.86 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  9.507 μs | 167.371 μs |  9.174 μs | 5.491 μs |  2.28 |    2.39 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 13.577 μs | 170.314 μs |  9.335 μs | 9.126 μs |  3.25 |    2.69 |    5 |     416 B |        7.43 |
| GetAllShardIds                   | 50         |  6.828 μs | 111.819 μs |  6.129 μs | 4.399 μs |  1.64 |    1.63 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  8.445 μs | 118.717 μs |  6.507 μs | 5.504 μs |  2.02 |    1.80 |    4 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  8.817 μs | 110.875 μs |  6.077 μs | 5.894 μs |  2.11 |    1.75 |    4 |     152 B |        2.71 |
