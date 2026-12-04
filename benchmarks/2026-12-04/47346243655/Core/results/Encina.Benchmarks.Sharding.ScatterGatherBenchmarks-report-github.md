```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|------------:|------:|--------:|-----:|--------:|--------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **3,544.1 ns** |  **1,033.86 ns** |    **56.67 ns** |  **1.00** |    **0.00** |    **3** |  **0.2136** |       **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   3,704.0 ns |    426.02 ns |    23.35 ns |  1.05 |    0.02 |    3 |  0.2174 |       - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  19,856.0 ns |  3,700.62 ns |   202.84 ns |  5.60 |    0.09 |    4 |  1.7090 |  0.2136 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   2,274.3 ns |    193.66 ns |    10.61 ns |  0.64 |    0.01 |    2 |  0.1373 |       - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     124.3 ns |     12.62 ns |     0.69 ns |  0.04 |    0.00 |    1 |  0.0062 |       - |     104 B |        0.03 |
|                                           |            |              |              |             |       |         |      |         |         |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **15,885.6 ns** |  **2,875.55 ns** |   **157.62 ns** | **1.000** |    **0.00** |    **4** |  **1.1292** |  **0.0305** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   3,899.2 ns |  2,926.97 ns |   160.44 ns | 0.245 |    0.01 |    3 |  0.2289 |       - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 158,686.1 ns | 20,702.22 ns | 1,134.76 ns | 9.990 |    0.11 |    5 | 14.4043 | 14.1602 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   2,322.8 ns |    337.03 ns |    18.47 ns | 0.146 |    0.00 |    2 |  0.1450 |       - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     137.9 ns |     20.63 ns |     1.13 ns | 0.009 |    0.00 |    1 |  0.0167 |       - |     280 B |        0.01 |
