```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error         | StdDev     | Ratio  | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|--------------:|-----------:|-------:|--------:|-----:|--------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |  **1,693.07 ns** |    **195.084 ns** |  **10.693 ns** |   **1.00** |    **0.00** |    **3** |  **0.1984** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |  1,689.03 ns |    110.003 ns |   6.030 ns |   1.00 |    0.01 |    3 |  0.2022 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  9,757.55 ns |  1,607.616 ns |  88.119 ns |   5.76 |    0.05 |    4 |  1.6937 | 0.1984 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |  1,084.62 ns |     44.754 ns |   2.453 ns |   0.64 |    0.00 |    2 |  0.1297 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |     63.68 ns |      8.961 ns |   0.491 ns |   0.04 |    0.00 |    1 |  0.0062 |      - |     104 B |        0.03 |
|                                           |            |              |               |            |        |         |      |         |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **7,476.76 ns** |  **1,236.711 ns** |  **67.788 ns** |  **1.000** |    **0.00** |    **4** |  **1.0376** | **0.0381** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |  1,753.93 ns |    123.822 ns |   6.787 ns |  0.235 |    0.00 |    3 |  0.2117 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 76,163.09 ns | 18,118.299 ns | 993.125 ns | 10.187 |    0.14 |    5 | 14.2822 | 7.2021 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |  1,108.19 ns |    127.652 ns |   6.997 ns |  0.148 |    0.00 |    2 |  0.1392 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     72.74 ns |     12.774 ns |   0.700 ns |  0.010 |    0.00 |    1 |  0.0167 |      - |     280 B |        0.02 |
