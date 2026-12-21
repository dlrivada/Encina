```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,122.90 ns** |    **74.993 ns** |  **4.111 ns** |  **1.00** |    **0.00** |    **3** | **0.0381** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,158.77 ns |   218.899 ns | 11.999 ns |  1.02 |    0.01 |    3 | 0.0381 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  14,888.25 ns | 1,233.817 ns | 67.630 ns |  7.01 |    0.03 |    4 | 0.3357 | 0.0458 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,282.86 ns |   218.658 ns | 11.985 ns |  0.60 |    0.00 |    2 | 0.0248 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |      85.32 ns |     6.035 ns |  0.331 ns |  0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |               |              |           |       |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **10,409.63 ns** |   **982.340 ns** | **53.845 ns** |  **1.00** |    **0.00** |    **4** | **0.1984** |      **-** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,074.84 ns |   876.342 ns | 48.035 ns |  0.20 |    0.00 |    3 | 0.0420 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 113,969.13 ns |   916.267 ns | 50.224 ns | 10.95 |    0.05 |    5 | 2.8076 | 1.5869 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,363.14 ns |    12.872 ns |  0.706 ns |  0.13 |    0.00 |    2 | 0.0267 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     107.52 ns |    10.092 ns |  0.553 ns |  0.01 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.02 |
