```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.52 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev    | Ratio  | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|----------:|-------:|--------:|-----:|--------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **3,030.2 ns** |    **323.38 ns** |  **17.73 ns** |   **1.00** |    **0.00** |    **3** |  **0.1984** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   3,087.4 ns |    313.14 ns |  17.16 ns |   1.02 |    0.01 |    3 |  0.2022 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  20,868.5 ns |  1,703.07 ns |  93.35 ns |   6.89 |    0.04 |    4 |  1.6785 | 0.1831 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   2,005.5 ns |  1,500.63 ns |  82.25 ns |   0.66 |    0.02 |    2 |  0.1297 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |     119.6 ns |      8.08 ns |   0.44 ns |   0.04 |    0.00 |    1 |  0.0062 |      - |     104 B |        0.03 |
|                                           |            |              |              |           |        |         |      |         |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **13,313.0 ns** |  **1,509.26 ns** |  **82.73 ns** |  **1.000** |    **0.00** |    **4** |  **1.0376** | **0.0305** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   3,247.4 ns |    351.95 ns |  19.29 ns |  0.244 |    0.00 |    3 |  0.2098 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 162,454.0 ns | 13,008.21 ns | 713.02 ns | 12.203 |    0.08 |    5 | 14.1602 | 7.3242 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,956.7 ns |    271.69 ns |  14.89 ns |  0.147 |    0.00 |    2 |  0.1373 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     129.4 ns |     23.37 ns |   1.28 ns |  0.010 |    0.00 |    1 |  0.0167 |      - |     280 B |        0.02 |
