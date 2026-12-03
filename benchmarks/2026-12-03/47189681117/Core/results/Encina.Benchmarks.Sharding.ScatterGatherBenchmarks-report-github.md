```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error         | StdDev       | Ratio  | RatioSD | Rank | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|--------------:|-------------:|-------:|--------:|-----:|--------:|--------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,474.67 ns** |    **303.662 ns** |    **16.645 ns** |   **1.00** |    **0.00** |    **3** |  **0.2136** |       **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,540.78 ns |    728.807 ns |    39.948 ns |   1.03 |    0.02 |    3 |  0.2174 |       - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  16,689.32 ns |  6,624.932 ns |   363.135 ns |   6.74 |    0.13 |    4 |  1.7090 |  0.2136 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,597.52 ns |    184.063 ns |    10.089 ns |   0.65 |    0.01 |    2 |  0.1373 |       - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |      99.37 ns |     13.865 ns |     0.760 ns |   0.04 |    0.00 |    1 |  0.0062 |       - |     104 B |        0.03 |
|                                           |            |               |               |              |        |         |      |         |         |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **11,305.57 ns** |  **3,847.479 ns** |   **210.893 ns** |  **1.000** |    **0.00** |    **4** |  **1.1444** |  **0.0305** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,520.85 ns |    538.847 ns |    29.536 ns |  0.223 |    0.00 |    3 |  0.2289 |       - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 131,286.48 ns | 40,693.488 ns | 2,230.547 ns | 11.615 |    0.25 |    5 | 14.4043 | 14.1602 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,607.44 ns |    300.967 ns |    16.497 ns |  0.142 |    0.00 |    2 |  0.1469 |       - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     103.97 ns |      6.698 ns |     0.367 ns |  0.009 |    0.00 |    1 |  0.0167 |       - |     280 B |        0.01 |
