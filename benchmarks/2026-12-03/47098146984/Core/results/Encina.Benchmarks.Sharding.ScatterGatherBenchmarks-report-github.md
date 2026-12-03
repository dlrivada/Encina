```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev      | Ratio  | RatioSD | Rank | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|------------:|-------:|--------:|-----:|--------:|--------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **3,190.3 ns** |    **596.68 ns** |    **32.71 ns** |   **1.00** |    **0.00** |    **3** |  **0.2136** |       **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   3,391.5 ns |    331.64 ns |    18.18 ns |   1.06 |    0.01 |    3 |  0.2174 |       - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  21,479.0 ns |  2,531.06 ns |   138.74 ns |   6.73 |    0.07 |    4 |  1.7090 |  0.2136 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   2,106.8 ns |    164.78 ns |     9.03 ns |   0.66 |    0.01 |    2 |  0.1373 |       - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     122.5 ns |     12.26 ns |     0.67 ns |   0.04 |    0.00 |    1 |  0.0062 |       - |     104 B |        0.03 |
|                                           |            |              |              |             |        |         |      |         |         |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **14,279.0 ns** |  **2,017.89 ns** |   **110.61 ns** |  **1.000** |    **0.00** |    **4** |  **1.1444** |  **0.0305** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   3,258.5 ns |     28.38 ns |     1.56 ns |  0.228 |    0.00 |    3 |  0.2289 |       - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 169,203.1 ns | 45,764.46 ns | 2,508.50 ns | 11.850 |    0.17 |    5 | 14.4043 | 14.1602 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   2,036.0 ns |    147.09 ns |     8.06 ns |  0.143 |    0.00 |    2 |  0.1450 |       - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     128.9 ns |     11.23 ns |     0.62 ns |  0.009 |    0.00 |    1 |  0.0167 |       - |     280 B |        0.01 |
