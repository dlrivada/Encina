```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.12 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error        | StdDev    | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|-------------:|----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,420.10 ns** |    **68.447 ns** |  **3.752 ns** |   **1.00** |    **0.00** |    **3** | **0.0420** |      **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,433.67 ns |   164.269 ns |  9.004 ns |   1.01 |    0.00 |    3 | 0.0420 |      - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  14,902.02 ns | 1,355.675 ns | 74.309 ns |   6.16 |    0.03 |    4 | 0.3357 | 0.0458 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,457.66 ns |   362.009 ns | 19.843 ns |   0.60 |    0.01 |    2 | 0.0267 |      - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |      89.84 ns |     4.365 ns |  0.239 ns |   0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |               |              |           |        |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **10,888.31 ns** |   **919.314 ns** | **50.391 ns** |  **1.000** |    **0.00** |    **4** | **0.2289** |      **-** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,466.71 ns |    37.953 ns |  2.080 ns |  0.227 |    0.00 |    3 | 0.0458 |      - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 109,482.75 ns |   208.701 ns | 11.440 ns | 10.055 |    0.04 |    5 | 2.8076 | 1.9531 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,459.27 ns |    57.876 ns |  3.172 ns |  0.134 |    0.00 |    2 | 0.0286 |      - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     100.82 ns |    11.595 ns |  0.636 ns |  0.009 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.01 |
