```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error       | StdDev     | Ratio | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|------------:|-----------:|------:|--------:|-----:|--------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |  **1,841.84 ns** |   **429.89 ns** |  **23.564 ns** |  **1.00** |    **0.00** |    **3** |  **0.1984** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |  1,870.51 ns | 1,028.48 ns |  56.374 ns |  1.02 |    0.03 |    3 |  0.2022 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          | 10,844.94 ns | 3,907.15 ns | 214.164 ns |  5.89 |    0.12 |    4 |  1.6937 | 0.1984 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |  1,181.38 ns |   120.65 ns |   6.613 ns |  0.64 |    0.01 |    2 |  0.1297 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |     72.18 ns |   167.11 ns |   9.160 ns |  0.04 |    0.00 |    1 |  0.0062 |      - |     104 B |        0.03 |
|                                           |            |              |             |            |       |         |      |         |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **8,384.01 ns** | **1,086.83 ns** |  **59.573 ns** | **1.000** |    **0.00** |    **4** |  **1.0376** | **0.0305** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |  1,938.57 ns |   484.42 ns |  26.553 ns | 0.231 |    0.00 |    3 |  0.2098 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 78,392.67 ns | 1,257.94 ns |  68.952 ns | 9.351 |    0.06 |    5 | 14.2822 | 7.2021 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |  1,285.36 ns |    93.17 ns |   5.107 ns | 0.153 |    0.00 |    2 |  0.1392 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     80.49 ns |    18.16 ns |   0.996 ns | 0.010 |    0.00 |    1 |  0.0167 |      - |     280 B |        0.02 |
