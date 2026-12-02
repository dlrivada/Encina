```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error       | StdDev     | Ratio | RatioSD | Rank | Gen0    | Gen1    | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|------------:|-----------:|------:|--------:|-----:|--------:|--------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |  **2,202.25 ns** |   **308.37 ns** |  **16.903 ns** |  **1.00** |    **0.00** |    **3** |  **0.2136** |       **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |  2,312.36 ns | 3,030.11 ns | 166.091 ns |  1.05 |    0.07 |    3 |  0.2174 |       - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          | 13,013.58 ns | 1,887.12 ns | 103.439 ns |  5.91 |    0.06 |    4 |  1.7090 |  0.2289 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |  1,365.71 ns | 1,005.46 ns |  55.113 ns |  0.62 |    0.02 |    2 |  0.1373 |       - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     71.93 ns |    14.74 ns |   0.808 ns |  0.03 |    0.00 |    1 |  0.0062 |       - |     104 B |        0.03 |
|                                           |            |              |             |            |       |         |      |         |         |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **9,640.38 ns** | **1,141.24 ns** |  **62.555 ns** | **1.000** |    **0.00** |    **4** |  **1.1444** |  **0.0305** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |  2,234.24 ns | 2,170.62 ns | 118.979 ns | 0.232 |    0.01 |    3 |  0.2289 |       - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 94,210.76 ns | 9,163.53 ns | 502.284 ns | 9.773 |    0.07 |    5 | 14.4043 | 14.2822 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |  1,329.72 ns |   153.07 ns |   8.390 ns | 0.138 |    0.00 |    2 |  0.1469 |       - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     85.77 ns |    30.69 ns |   1.682 ns | 0.009 |    0.00 |    1 |  0.0167 |       - |     280 B |        0.01 |
