```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                           | ShardCount | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **2.614 μs** | **0.6681 μs** | **0.9366 μs** | **2.205 μs** |  **1.09** |    **0.47** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 2.191 μs | 0.5815 μs | 0.8339 μs | 1.694 μs |  0.91 |    0.42 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          | 2.517 μs | 0.6633 μs | 0.9723 μs | 1.980 μs |  1.05 |    0.48 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 2.741 μs | 0.1508 μs | 0.2064 μs | 2.699 μs |  1.14 |    0.29 |    3 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 5.816 μs | 0.1833 μs | 0.2509 μs | 5.805 μs |  2.42 |    0.60 |    5 |     416 B |        7.43 |
| GetAllShardIds                   | 3          | 3.346 μs | 0.7014 μs | 0.9833 μs | 2.934 μs |  1.39 |    0.53 |    3 |     104 B |        1.86 |
| GetShardConnectionString         | 3          | 2.314 μs | 0.1617 μs | 0.2267 μs | 2.273 μs |  0.96 |    0.25 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          | 4.022 μs | 0.3019 μs | 0.4133 μs | 3.889 μs |  1.67 |    0.44 |    4 |     152 B |        2.71 |
|                                  |            |          |           |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **5.029 μs** | **1.1241 μs** | **1.5759 μs** | **6.143 μs** |  **1.11** |    **0.50** |    **5** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 2.169 μs | 0.1324 μs | 0.1899 μs | 2.215 μs |  0.48 |    0.16 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         | 2.985 μs | 0.1668 μs | 0.2338 μs | 2.998 μs |  0.66 |    0.21 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         | 4.567 μs | 0.2718 μs | 0.3898 μs | 4.521 μs |  1.00 |    0.33 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 9.002 μs | 0.5265 μs | 0.7381 μs | 8.899 μs |  1.98 |    0.64 |    7 |     416 B |        7.43 |
| GetAllShardIds                   | 50         | 3.851 μs | 0.2467 μs | 0.3538 μs | 3.908 μs |  0.85 |    0.28 |    3 |     480 B |        8.57 |
| GetShardConnectionString         | 50         | 5.252 μs | 0.8288 μs | 1.1887 μs | 5.252 μs |  1.15 |    0.45 |    5 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         | 7.156 μs | 0.9858 μs | 1.3820 μs | 7.492 μs |  1.57 |    0.58 |    6 |     152 B |        2.71 |
