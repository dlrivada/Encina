```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev      | Ratio  | RatioSD | Rank | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|------------:|-------:|--------:|-----:|--------:|--------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,633.7 ns** |     **88.46 ns** |     **4.85 ns** |   **1.00** |    **0.00** |    **3** |  **0.2136** |       **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,692.1 ns |  1,559.58 ns |    85.49 ns |   1.02 |    0.03 |    3 |  0.2174 |       - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  17,905.7 ns |  3,108.82 ns |   170.40 ns |   6.80 |    0.06 |    4 |  1.7090 |  0.2136 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,689.7 ns |    109.92 ns |     6.02 ns |   0.64 |    0.00 |    2 |  0.1373 |       - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     100.5 ns |      8.30 ns |     0.45 ns |   0.04 |    0.00 |    1 |  0.0062 |       - |     104 B |        0.03 |
|                                           |            |              |              |             |        |         |      |         |         |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **11,758.9 ns** |  **1,446.60 ns** |    **79.29 ns** |  **1.000** |    **0.00** |    **4** |  **1.1444** |  **0.0305** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,683.1 ns |    993.36 ns |    54.45 ns |  0.228 |    0.00 |    3 |  0.2289 |       - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 135,796.9 ns | 39,800.62 ns | 2,181.61 ns | 11.549 |    0.17 |    5 | 14.4043 | 14.1602 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,648.8 ns |    306.74 ns |    16.81 ns |  0.140 |    0.00 |    2 |  0.1469 |       - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     113.7 ns |     31.76 ns |     1.74 ns |  0.010 |    0.00 |    1 |  0.0167 |       - |     280 B |        0.01 |
