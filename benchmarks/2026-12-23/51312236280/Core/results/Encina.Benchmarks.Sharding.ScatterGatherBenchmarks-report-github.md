```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,830.2 ns** |     **71.31 ns** |   **3.91 ns** |  **1.00** |    **0.00** |    **3** | **0.0381** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,854.3 ns |    230.75 ns |  12.65 ns |  1.01 |    0.00 |    3 | 0.0381 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  19,554.5 ns |  1,964.92 ns | 107.70 ns |  6.91 |    0.03 |    4 | 0.3357 | 0.0305 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,745.8 ns |    103.66 ns |   5.68 ns |  0.62 |    0.00 |    2 | 0.0248 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |     119.1 ns |     11.65 ns |   0.64 ns |  0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |              |              |           |       |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **13,693.6 ns** |    **701.60 ns** |  **38.46 ns** |  **1.00** |    **0.00** |    **4** | **0.1984** |      **-** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,875.5 ns |    352.06 ns |  19.30 ns |  0.21 |    0.00 |    3 | 0.0420 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 153,091.7 ns | 14,774.88 ns | 809.86 ns | 11.18 |    0.06 |    5 | 2.6855 | 1.4648 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,786.3 ns |     74.39 ns |   4.08 ns |  0.13 |    0.00 |    2 | 0.0267 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     137.8 ns |     15.01 ns |   0.82 ns |  0.01 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.02 |
