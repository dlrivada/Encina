```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev      | Ratio  | RatioSD | Rank | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|------------:|-------:|--------:|-----:|--------:|--------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **3,606.1 ns** |  **1,666.39 ns** |    **91.34 ns** |   **1.00** |    **0.00** |    **3** |  **0.2136** |       **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   3,635.5 ns |    170.74 ns |     9.36 ns |   1.01 |    0.02 |    3 |  0.2174 |       - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  20,885.1 ns |  4,591.35 ns |   251.67 ns |   5.79 |    0.14 |    4 |  1.7090 |  0.2136 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   2,328.3 ns |    178.99 ns |     9.81 ns |   0.65 |    0.01 |    2 |  0.1373 |       - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     118.0 ns |     17.98 ns |     0.99 ns |   0.03 |    0.00 |    1 |  0.0062 |       - |     104 B |        0.03 |
|                                           |            |              |              |             |        |         |      |         |         |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **15,705.7 ns** |    **502.85 ns** |    **27.56 ns** |  **1.000** |    **0.00** |    **4** |  **1.1292** |  **0.0305** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   3,741.0 ns |    615.46 ns |    33.74 ns |  0.238 |    0.00 |    3 |  0.2289 |       - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 163,382.5 ns | 26,691.10 ns | 1,463.03 ns | 10.403 |    0.08 |    5 | 14.4043 | 14.1602 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   2,352.9 ns |    172.09 ns |     9.43 ns |  0.150 |    0.00 |    2 |  0.1450 |       - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     140.8 ns |      9.74 ns |     0.53 ns |  0.009 |    0.00 |    1 |  0.0167 |       - |     280 B |        0.01 |
