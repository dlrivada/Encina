```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.52 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                    | ShardCount | Mean         | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **3,369.3 ns** |  **10.69 ns** |  **14.98 ns** |  **1.00** |    **0.00** |    **3** | **0.0420** |      **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   3,417.6 ns |   7.56 ns |  10.60 ns |  1.01 |    0.01 |    3 | 0.0381 |      - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  21,153.1 ns | 184.20 ns | 258.22 ns |  6.28 |    0.08 |    4 | 0.3357 | 0.0305 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   2,038.3 ns |   8.65 ns |  12.95 ns |  0.60 |    0.00 |    2 | 0.0267 |      - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     124.4 ns |   0.19 ns |   0.27 ns |  0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |              |           |           |       |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **15,233.3 ns** |  **22.22 ns** |  **29.67 ns** |  **1.00** |    **0.00** |    **4** | **0.2289** |      **-** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   3,489.9 ns |  13.27 ns |  19.03 ns |  0.23 |    0.00 |    3 | 0.0458 |      - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 160,238.4 ns | 261.77 ns | 375.43 ns | 10.52 |    0.03 |    5 | 2.6855 | 1.9531 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   2,066.4 ns |  18.01 ns |  25.25 ns |  0.14 |    0.00 |    2 | 0.0267 |      - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     154.5 ns |   0.99 ns |   1.42 ns |  0.01 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.01 |
