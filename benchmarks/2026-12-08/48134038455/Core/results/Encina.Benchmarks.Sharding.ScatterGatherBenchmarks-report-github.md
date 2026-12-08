```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.71GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.39 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev      | Ratio  | RatioSD | Rank | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|------------:|-------:|--------:|-----:|--------:|--------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **3,503.4 ns** |    **556.21 ns** |    **30.49 ns** |   **1.00** |    **0.00** |    **3** |  **0.2136** |       **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   3,622.9 ns |    465.67 ns |    25.52 ns |   1.03 |    0.01 |    3 |  0.2174 |       - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  20,213.4 ns |  4,198.62 ns |   230.14 ns |   5.77 |    0.07 |    4 |  1.7090 |  0.2136 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   2,303.8 ns |    194.00 ns |    10.63 ns |   0.66 |    0.01 |    2 |  0.1373 |       - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     121.6 ns |     20.98 ns |     1.15 ns |   0.03 |    0.00 |    1 |  0.0062 |       - |     104 B |        0.03 |
|                                           |            |              |              |             |        |         |      |         |         |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **15,304.7 ns** |  **2,213.44 ns** |   **121.33 ns** |  **1.000** |    **0.00** |    **4** |  **1.1444** |  **0.0305** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   3,557.2 ns |    311.92 ns |    17.10 ns |  0.232 |    0.00 |    3 |  0.2289 |       - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 154,552.6 ns | 48,853.70 ns | 2,677.84 ns | 10.099 |    0.17 |    5 | 14.4043 | 14.1602 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   2,331.1 ns |    247.82 ns |    13.58 ns |  0.152 |    0.00 |    2 |  0.1450 |       - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     135.3 ns |     43.02 ns |     2.36 ns |  0.009 |    0.00 |    1 |  0.0167 |       - |     280 B |        0.01 |
