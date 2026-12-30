```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error       | StdDev     | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|------------:|-----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,353.81 ns** |   **350.24 ns** |  **19.198 ns** |  **1.00** |    **0.00** |    **3** |  **0.1984** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,397.94 ns |    53.81 ns |   2.949 ns |  1.02 |    0.01 |    3 |  0.2022 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  17,178.13 ns | 2,058.96 ns | 112.858 ns |  7.30 |    0.07 |    4 |  1.6785 | 0.1831 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,518.95 ns |    82.46 ns |   4.520 ns |  0.65 |    0.00 |    2 |  0.1297 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |      93.90 ns |    15.10 ns |   0.827 ns |  0.04 |    0.00 |    1 |  0.0062 |      - |     104 B |        0.03 |
|                                           |            |               |             |            |       |         |      |         |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **10,098.50 ns** | **1,453.55 ns** |  **79.674 ns** |  **1.00** |    **0.00** |    **4** |  **1.0376** | **0.0305** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,392.04 ns |   273.01 ns |  14.965 ns |  0.24 |    0.00 |    3 |  0.2098 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 132,656.43 ns | 9,417.57 ns | 516.209 ns | 13.14 |    0.10 |    5 | 14.1602 | 7.3242 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,504.56 ns |   116.03 ns |   6.360 ns |  0.15 |    0.00 |    2 |  0.1392 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     101.45 ns |    16.43 ns |   0.901 ns |  0.01 |    0.00 |    1 |  0.0167 |      - |     280 B |        0.02 |
