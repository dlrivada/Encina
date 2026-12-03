```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.32 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,765.9 ns** |    **948.77 ns** |    **52.01 ns** |  **1.00** |    **0.00** |    **3** | **0.0420** |      **-** |    **3616 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,695.0 ns |     89.90 ns |     4.93 ns |  0.97 |    0.02 |    3 | 0.0420 |      - |    3672 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  16,409.3 ns |  8,384.40 ns |   459.58 ns |  5.93 |    0.17 |    4 | 0.3357 | 0.0305 |   28648 B |        7.92 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,640.9 ns |    361.36 ns |    19.81 ns |  0.59 |    0.01 |    2 | 0.0267 |      - |    2312 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     109.6 ns |     14.78 ns |     0.81 ns |  0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |              |              |             |       |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **12,055.6 ns** |  **4,019.49 ns** |   **220.32 ns** |  **1.00** |    **0.00** |    **4** | **0.2289** |      **-** |   **19256 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,802.5 ns |    800.01 ns |    43.85 ns |  0.23 |    0.00 |    3 | 0.0458 |      - |    3848 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 126,116.3 ns | 42,892.05 ns | 2,351.06 ns | 10.46 |    0.24 |    5 | 2.6855 | 1.9531 |  242544 B |       12.60 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,642.9 ns |     76.86 ns |     4.21 ns |  0.14 |    0.00 |    2 | 0.0286 |      - |    2488 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     121.5 ns |     56.43 ns |     3.09 ns |  0.01 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.01 |
