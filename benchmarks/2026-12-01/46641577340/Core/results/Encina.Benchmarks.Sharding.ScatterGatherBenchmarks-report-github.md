```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error        | StdDev       | Ratio  | RatioSD | Rank | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|-------------:|-------------:|-------:|--------:|-----:|--------:|--------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,481.51 ns** |    **395.05 ns** |    **21.654 ns** |   **1.00** |    **0.00** |    **3** |  **0.2136** |       **-** |    **3592 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,498.29 ns |    386.32 ns |    21.175 ns |   1.01 |    0.01 |    3 |  0.2174 |       - |    3648 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  17,036.45 ns |  4,296.48 ns |   235.505 ns |   6.87 |    0.10 |    4 |  1.7090 |  0.2136 |   28624 B |        7.97 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,624.02 ns |    276.75 ns |    15.169 ns |   0.65 |    0.01 |    2 |  0.1373 |       - |    2304 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |      99.41 ns |     24.94 ns |     1.367 ns |   0.04 |    0.00 |    1 |  0.0062 |       - |     104 B |        0.03 |
|                                           |            |               |              |              |        |         |      |         |         |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **11,382.86 ns** |  **4,597.91 ns** |   **252.027 ns** |  **1.000** |    **0.00** |    **4** |  **1.1292** |  **0.0458** |   **19056 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,544.63 ns |    572.81 ns |    31.398 ns |  0.224 |    0.00 |    3 |  0.2251 |       - |    3824 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 132,686.85 ns | 21,202.71 ns | 1,162.192 ns | 11.661 |    0.24 |    5 | 14.4043 | 10.4980 |  242344 B |       12.72 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,601.75 ns |    148.98 ns |     8.166 ns |  0.141 |    0.00 |    2 |  0.1469 |       - |    2480 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     102.62 ns |     16.93 ns |     0.928 ns |  0.009 |    0.00 |    1 |  0.0167 |       - |     280 B |        0.01 |
