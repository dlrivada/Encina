```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|-----------:|------:|--------:|-----:|--------:|--------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |  **1,806.88 ns** |    **42.489 ns** |   **2.329 ns** |  **1.00** |    **0.00** |    **3** |  **0.2136** |       **-** |    **3592 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |  1,740.86 ns |    70.674 ns |   3.874 ns |  0.96 |    0.00 |    3 |  0.2174 |       - |    3648 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  9,972.54 ns | 1,264.456 ns |  69.309 ns |  5.52 |    0.03 |    4 |  1.7090 |  0.2289 |   28624 B |        7.97 |
| &#39;Scatter-gather single shard&#39;             | 3          |  1,085.08 ns |   129.106 ns |   7.077 ns |  0.60 |    0.00 |    2 |  0.1373 |       - |    2304 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     61.92 ns |     9.554 ns |   0.524 ns |  0.03 |    0.00 |    1 |  0.0062 |       - |     104 B |        0.03 |
|                                           |            |              |              |            |       |         |      |         |         |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **7,860.47 ns** |   **772.743 ns** |  **42.357 ns** | **1.000** |    **0.00** |    **4** |  **1.1292** |  **0.0458** |   **19056 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |  1,757.32 ns |   148.109 ns |   8.118 ns | 0.224 |    0.00 |    3 |  0.2270 |       - |    3824 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 74,272.99 ns | 5,554.612 ns | 304.467 ns | 9.449 |    0.06 |    5 | 14.4043 | 11.2305 |  242344 B |       12.72 |
| &#39;Scatter-gather single shard&#39;             | 25         |  1,148.10 ns |   188.805 ns |  10.349 ns | 0.146 |    0.00 |    2 |  0.1469 |       - |    2480 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     71.32 ns |     4.368 ns |   0.239 ns | 0.009 |    0.00 |    1 |  0.0167 |       - |     280 B |        0.01 |
