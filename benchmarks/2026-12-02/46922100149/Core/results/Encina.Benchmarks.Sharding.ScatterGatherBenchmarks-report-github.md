```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.07 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error        | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|-------------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,331.92 ns** |   **325.414 ns** |  **17.837 ns** |   **1.00** |    **0.00** |    **3** | **0.0420** |      **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,392.15 ns |   103.748 ns |   5.687 ns |   1.03 |    0.01 |    3 | 0.0420 |      - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  13,871.56 ns |   407.807 ns |  22.353 ns |   5.95 |    0.04 |    4 | 0.3357 | 0.0458 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,420.34 ns |   215.149 ns |  11.793 ns |   0.61 |    0.01 |    2 | 0.0267 |      - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |      86.07 ns |     2.431 ns |   0.133 ns |   0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |               |              |            |        |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **10,439.69 ns** |   **653.309 ns** |  **35.810 ns** |  **1.000** |    **0.00** |    **4** | **0.2289** |      **-** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,366.61 ns |   112.045 ns |   6.142 ns |  0.227 |    0.00 |    3 | 0.0458 |      - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 105,900.60 ns | 8,621.465 ns | 472.572 ns | 10.144 |    0.05 |    5 | 2.8076 | 1.9531 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,422.88 ns |    94.288 ns |   5.168 ns |  0.136 |    0.00 |    2 | 0.0286 |      - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |      97.82 ns |     2.656 ns |   0.146 ns |  0.009 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.01 |
