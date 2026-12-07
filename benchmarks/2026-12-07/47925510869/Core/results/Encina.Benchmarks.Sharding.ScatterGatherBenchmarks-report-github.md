```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|----------:|------:|--------:|-----:|--------:|--------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **3,508.5 ns** |    **547.58 ns** |  **30.01 ns** |  **1.00** |    **0.00** |    **3** |  **0.2136** |       **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   3,593.8 ns |    405.37 ns |  22.22 ns |  1.02 |    0.01 |    3 |  0.2174 |       - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  19,562.2 ns |  3,096.12 ns | 169.71 ns |  5.58 |    0.06 |    4 |  1.7090 |  0.2136 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   2,287.7 ns |    167.85 ns |   9.20 ns |  0.65 |    0.01 |    2 |  0.1373 |       - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     119.7 ns |      6.62 ns |   0.36 ns |  0.03 |    0.00 |    1 |  0.0062 |       - |     104 B |        0.03 |
|                                           |            |              |              |           |       |         |      |         |         |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **16,454.0 ns** |    **631.78 ns** |  **34.63 ns** | **1.000** |    **0.00** |    **4** |  **1.1292** |  **0.0305** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   3,674.0 ns |    123.92 ns |   6.79 ns | 0.223 |    0.00 |    3 |  0.2289 |       - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 152,741.0 ns | 11,695.49 ns | 641.07 ns | 9.283 |    0.04 |    5 | 14.4043 | 14.1602 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   2,248.6 ns |    468.87 ns |  25.70 ns | 0.137 |    0.00 |    2 |  0.1450 |       - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     135.7 ns |     33.08 ns |   1.81 ns | 0.008 |    0.00 |    1 |  0.0167 |       - |     280 B |        0.01 |
