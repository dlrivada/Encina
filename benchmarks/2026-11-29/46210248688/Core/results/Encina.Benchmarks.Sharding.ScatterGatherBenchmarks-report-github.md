```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.25GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | ShardCount | Mean         | Error     | StdDev    | Median       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|----------:|----------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,385.4 ns** |   **8.01 ns** |  **11.99 ns** |   **2,382.1 ns** |  **1.00** |    **0.01** |    **3** | **0.0420** |      **-** |    **3648 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,380.8 ns |   6.50 ns |   9.73 ns |   2,380.5 ns |  1.00 |    0.01 |    3 | 0.0420 |      - |    3704 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  15,926.2 ns |  29.70 ns |  41.64 ns |  15,937.3 ns |  6.68 |    0.04 |    4 | 0.3357 | 0.0305 |   28704 B |        7.87 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,460.9 ns |  13.81 ns |  20.67 ns |   1,460.5 ns |  0.61 |    0.01 |    2 | 0.0267 |      - |    2328 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     104.1 ns |   2.27 ns |   3.32 ns |     106.8 ns |  0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |              |           |           |              |       |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **11,278.8 ns** |  **58.84 ns** |  **86.25 ns** |  **11,308.6 ns** |  **1.00** |    **0.01** |    **4** | **0.2289** |      **-** |   **19464 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,382.9 ns |  15.53 ns |  23.25 ns |   2,388.8 ns |  0.21 |    0.00 |    3 | 0.0458 |      - |    3880 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 119,841.5 ns | 665.23 ns | 995.69 ns | 119,917.1 ns | 10.63 |    0.12 |    5 | 2.8076 | 1.8311 |  242952 B |       12.48 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,433.5 ns |   9.78 ns |  14.63 ns |   1,437.6 ns |  0.13 |    0.00 |    2 | 0.0286 |      - |    2504 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     135.5 ns |   3.35 ns |   4.80 ns |     132.6 ns |  0.01 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.01 |
