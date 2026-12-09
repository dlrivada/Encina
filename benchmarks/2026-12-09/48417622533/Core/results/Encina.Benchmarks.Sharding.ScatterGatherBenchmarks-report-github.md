```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,824.0 ns** |    **220.77 ns** |  **12.10 ns** |  **1.00** |    **0.00** |    **3** | **0.0381** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,812.5 ns |    189.50 ns |  10.39 ns |  1.00 |    0.00 |    3 | 0.0381 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  18,689.8 ns |  1,131.24 ns |  62.01 ns |  6.62 |    0.03 |    4 | 0.3357 | 0.0305 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,732.7 ns |     21.71 ns |   1.19 ns |  0.61 |    0.00 |    2 | 0.0248 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |     114.6 ns |      5.71 ns |   0.31 ns |  0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |              |              |           |       |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **13,355.1 ns** |    **399.91 ns** |  **21.92 ns** |  **1.00** |    **0.00** |    **4** | **0.1984** |      **-** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,810.2 ns |     63.64 ns |   3.49 ns |  0.21 |    0.00 |    3 | 0.0420 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 147,104.8 ns | 10,447.87 ns | 572.68 ns | 11.01 |    0.04 |    5 | 2.6855 | 1.4648 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,729.2 ns |    202.79 ns |  11.12 ns |  0.13 |    0.00 |    2 | 0.0267 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     135.8 ns |     18.52 ns |   1.02 ns |  0.01 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.02 |
