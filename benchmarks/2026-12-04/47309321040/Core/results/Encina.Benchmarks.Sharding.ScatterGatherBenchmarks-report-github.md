```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.06 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error        | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|-------------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,517.46 ns** |    **59.377 ns** |   **3.255 ns** |   **1.00** |    **0.00** |    **3** | **0.0420** |      **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,529.89 ns |    57.205 ns |   3.136 ns |   1.00 |    0.00 |    3 | 0.0420 |      - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  15,785.63 ns |   323.670 ns |  17.741 ns |   6.27 |    0.01 |    4 | 0.3357 | 0.0305 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,518.89 ns |    84.743 ns |   4.645 ns |   0.60 |    0.00 |    2 | 0.0267 |      - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |      90.21 ns |     8.580 ns |   0.470 ns |   0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |               |              |            |        |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **11,766.36 ns** |   **611.738 ns** |  **33.531 ns** |  **1.000** |    **0.00** |    **4** | **0.2289** |      **-** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,564.97 ns |   171.791 ns |   9.416 ns |  0.218 |    0.00 |    3 | 0.0458 |      - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 125,583.41 ns | 8,746.086 ns | 479.402 ns | 10.673 |    0.04 |    5 | 2.6855 | 1.9531 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,532.48 ns |   164.329 ns |   9.007 ns |  0.130 |    0.00 |    2 | 0.0286 |      - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     117.30 ns |     2.106 ns |   0.115 ns |  0.010 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.01 |
