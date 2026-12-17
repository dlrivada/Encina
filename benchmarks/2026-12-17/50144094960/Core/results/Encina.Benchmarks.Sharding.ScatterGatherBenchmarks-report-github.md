```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev      | Ratio  | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|------------:|-------:|--------:|-----:|--------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **3,180.2 ns** |    **332.11 ns** |    **18.20 ns** |   **1.00** |    **0.00** |    **3** |  **0.1984** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   3,262.9 ns |    659.89 ns |    36.17 ns |   1.03 |    0.01 |    3 |  0.2022 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  19,739.4 ns |  2,732.28 ns |   149.77 ns |   6.21 |    0.05 |    4 |  1.6785 | 0.1831 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   2,014.7 ns |    352.52 ns |    19.32 ns |   0.63 |    0.01 |    2 |  0.1297 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |     116.2 ns |     19.45 ns |     1.07 ns |   0.04 |    0.00 |    1 |  0.0062 |      - |     104 B |        0.03 |
|                                           |            |              |              |             |        |         |      |         |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **14,194.3 ns** |    **476.67 ns** |    **26.13 ns** |  **1.000** |    **0.00** |    **4** |  **1.0376** | **0.0305** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   3,254.9 ns |     90.95 ns |     4.99 ns |  0.229 |    0.00 |    3 |  0.2098 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 150,955.9 ns | 23,063.07 ns | 1,264.16 ns | 10.635 |    0.08 |    5 | 14.1602 | 7.3242 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,983.4 ns |    401.73 ns |    22.02 ns |  0.140 |    0.00 |    2 |  0.1373 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     126.4 ns |     36.34 ns |     1.99 ns |  0.009 |    0.00 |    1 |  0.0167 |      - |     280 B |        0.02 |
