```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.1 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error         | StdDev       | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|--------------:|-------------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,471.14 ns** |    **477.527 ns** |    **26.175 ns** |   **1.00** |    **0.00** |    **3** | **0.0420** |      **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,471.36 ns |    491.672 ns |    26.950 ns |   1.00 |    0.01 |    3 | 0.0420 |      - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  14,905.20 ns |  4,545.025 ns |   249.128 ns |   6.03 |    0.10 |    4 | 0.3357 | 0.0305 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,495.03 ns |    327.384 ns |    17.945 ns |   0.61 |    0.01 |    2 | 0.0267 |      - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |      90.43 ns |      3.605 ns |     0.198 ns |   0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |               |               |              |        |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **11,179.15 ns** |  **1,954.077 ns** |   **107.110 ns** |  **1.000** |    **0.00** |    **4** | **0.2289** |      **-** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,503.46 ns |    695.475 ns |    38.121 ns |  0.224 |    0.00 |    3 | 0.0458 |      - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 119,007.71 ns | 47,646.399 ns | 2,611.660 ns | 10.646 |    0.22 |    5 | 2.8076 | 1.9531 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,487.43 ns |    202.792 ns |    11.116 ns |  0.133 |    0.00 |    2 | 0.0286 |      - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     105.72 ns |     55.801 ns |     3.059 ns |  0.009 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.01 |
