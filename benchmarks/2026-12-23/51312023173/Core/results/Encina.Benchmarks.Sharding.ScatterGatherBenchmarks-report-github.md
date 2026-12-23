```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error       | StdDev    | Ratio  | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|------------:|----------:|-------:|--------:|-----:|--------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **3,042.3 ns** |   **553.61 ns** |  **30.35 ns** |   **1.00** |    **0.00** |    **3** |  **0.1984** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   3,155.9 ns | 1,657.01 ns |  90.83 ns |   1.04 |    0.03 |    3 |  0.2022 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  21,248.6 ns | 4,370.35 ns | 239.55 ns |   6.98 |    0.09 |    4 |  1.6785 | 0.1831 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,968.2 ns |   260.08 ns |  14.26 ns |   0.65 |    0.01 |    2 |  0.1297 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |     118.4 ns |     5.77 ns |   0.32 ns |   0.04 |    0.00 |    1 |  0.0062 |      - |     104 B |        0.03 |
|                                           |            |              |             |           |        |         |      |         |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **13,360.7 ns** | **2,309.31 ns** | **126.58 ns** |  **1.000** |    **0.00** |    **4** |  **1.0376** | **0.0305** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   3,124.6 ns |   203.35 ns |  11.15 ns |  0.234 |    0.00 |    3 |  0.2098 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 163,032.5 ns | 7,471.31 ns | 409.53 ns | 12.203 |    0.10 |    5 | 14.1602 | 7.3242 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,979.0 ns |   264.73 ns |  14.51 ns |  0.148 |    0.00 |    2 |  0.1373 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     131.1 ns |    16.54 ns |   0.91 ns |  0.010 |    0.00 |    1 |  0.0167 |      - |     280 B |        0.02 |
