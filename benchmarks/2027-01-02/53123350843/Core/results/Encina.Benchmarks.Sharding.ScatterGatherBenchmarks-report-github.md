```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.77GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **3,845.3 ns** |     **67.01 ns** |     **3.67 ns** |  **1.00** |    **0.00** |    **3** | **0.1297** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   3,814.2 ns |    121.21 ns |     6.64 ns |  0.99 |    0.00 |    3 | 0.1335 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  20,788.9 ns |    921.57 ns |    50.51 ns |  5.41 |    0.01 |    4 | 1.1292 | 0.1526 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   2,355.7 ns |     81.94 ns |     4.49 ns |  0.61 |    0.00 |    2 | 0.0839 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |     114.9 ns |     12.79 ns |     0.70 ns |  0.03 |    0.00 |    1 | 0.0041 |      - |     104 B |        0.03 |
|                                           |            |              |              |             |       |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **16,465.9 ns** |  **2,805.26 ns** |   **153.77 ns** | **1.000** |    **0.00** |    **4** | **0.6714** |      **-** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   3,712.3 ns |    291.67 ns |    15.99 ns | 0.225 |    0.00 |    3 | 0.1411 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 160,941.8 ns | 25,944.35 ns | 1,422.10 ns | 9.775 |    0.11 |    5 | 9.5215 | 6.5918 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   2,427.8 ns |    113.78 ns |     6.24 ns | 0.147 |    0.00 |    2 | 0.0916 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     141.7 ns |      3.20 ns |     0.18 ns | 0.009 |    0.00 |    1 | 0.0110 |      - |     280 B |        0.02 |
