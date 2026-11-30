```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **2.460 μs** |  **7.792 μs** | **0.4271 μs** |  **1.02** |    **0.22** |    **1** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 1.821 μs |  5.908 μs | 0.3239 μs |  0.76 |    0.17 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          | 2.070 μs |  3.271 μs | 0.1793 μs |  0.86 |    0.15 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 3.142 μs | 11.944 μs | 0.6547 μs |  1.30 |    0.31 |    1 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 3.806 μs |  8.706 μs | 0.4772 μs |  1.58 |    0.30 |    2 |     416 B |        7.43 |
| GetAllShardIds                   | 3          | 2.779 μs |  3.658 μs | 0.2005 μs |  1.15 |    0.19 |    1 |     104 B |        1.86 |
| GetShardConnectionString         | 3          | 2.474 μs |  5.221 μs | 0.2862 μs |  1.03 |    0.19 |    1 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          | 4.326 μs |  6.641 μs | 0.3640 μs |  1.80 |    0.31 |    2 |     152 B |        2.71 |
|                                  |            |          |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **2.954 μs** |  **1.749 μs** | **0.0959 μs** |  **1.00** |    **0.04** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 1.696 μs |  1.964 μs | 0.1076 μs |  0.57 |    0.04 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         | 2.010 μs |  2.658 μs | 0.1457 μs |  0.68 |    0.05 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         | 3.501 μs | 16.672 μs | 0.9139 μs |  1.19 |    0.27 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 7.018 μs | 19.066 μs | 1.0450 μs |  2.38 |    0.31 |    4 |     416 B |        7.43 |
| GetAllShardIds                   | 50         | 2.881 μs |  2.700 μs | 0.1480 μs |  0.98 |    0.05 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         | 3.293 μs |  4.048 μs | 0.2219 μs |  1.12 |    0.07 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         | 4.600 μs |  8.655 μs | 0.4744 μs |  1.56 |    0.15 |    3 |     152 B |        2.71 |
