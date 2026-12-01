```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev      | Ratio  | RatioSD | Rank | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|------------:|-------:|--------:|-----:|--------:|--------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,620.6 ns** |    **424.08 ns** |    **23.25 ns** |   **1.00** |    **0.00** |    **3** |  **0.2136** |       **-** |    **3592 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,663.9 ns |    111.02 ns |     6.09 ns |   1.02 |    0.01 |    3 |  0.2174 |       - |    3648 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  17,732.4 ns |    877.78 ns |    48.11 ns |   6.77 |    0.05 |    4 |  1.7090 |  0.2136 |   28624 B |        7.97 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,726.3 ns |    800.68 ns |    43.89 ns |   0.66 |    0.02 |    2 |  0.1373 |       - |    2304 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     102.7 ns |     11.66 ns |     0.64 ns |   0.04 |    0.00 |    1 |  0.0062 |       - |     104 B |        0.03 |
|                                           |            |              |              |             |        |         |      |         |         |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **11,922.9 ns** |  **3,729.58 ns** |   **204.43 ns** |  **1.000** |    **0.00** |    **4** |  **1.1292** |  **0.0458** |   **19056 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,703.9 ns |    807.38 ns |    44.26 ns |  0.227 |    0.00 |    3 |  0.2251 |       - |    3824 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 140,439.3 ns | 71,954.93 ns | 3,944.09 ns | 11.781 |    0.33 |    5 | 14.4043 | 10.4980 |  242344 B |       12.72 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,728.3 ns |    207.56 ns |    11.38 ns |  0.145 |    0.00 |    2 |  0.1469 |       - |    2480 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     106.5 ns |     18.30 ns |     1.00 ns |  0.009 |    0.00 |    1 |  0.0167 |       - |     280 B |        0.01 |
