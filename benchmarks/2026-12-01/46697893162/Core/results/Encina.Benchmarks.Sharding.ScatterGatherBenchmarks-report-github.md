```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **3,261.0 ns** |    **195.84 ns** |  **10.73 ns** |  **1.00** |    **0.00** |    **3** | **0.0420** |      **-** |    **3592 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   3,308.8 ns |    190.16 ns |  10.42 ns |  1.01 |    0.00 |    3 | 0.0420 |      - |    3648 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  20,769.4 ns |  1,054.21 ns |  57.78 ns |  6.37 |    0.02 |    4 | 0.3357 | 0.0305 |   28624 B |        7.97 |
| &#39;Scatter-gather single shard&#39;             | 3          |   2,002.9 ns |     69.77 ns |   3.82 ns |  0.61 |    0.00 |    2 | 0.0267 |      - |    2304 B |        0.64 |
| &#39;Topology lookup all shards&#39;              | 3          |     122.9 ns |     12.27 ns |   0.67 ns |  0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |              |              |           |       |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **14,676.3 ns** |    **924.41 ns** |  **50.67 ns** |  **1.00** |    **0.00** |    **4** | **0.2136** |      **-** |   **19056 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   3,360.1 ns |    321.15 ns |  17.60 ns |  0.23 |    0.00 |    3 | 0.0420 |      - |    3824 B |        0.20 |
| &#39;Scatter-gather with large results&#39;       | 25         | 157,180.0 ns | 14,419.09 ns | 790.36 ns | 10.71 |    0.06 |    5 | 2.6855 | 1.7090 |  242344 B |       12.72 |
| &#39;Scatter-gather single shard&#39;             | 25         |   2,029.5 ns |    163.73 ns |   8.97 ns |  0.14 |    0.00 |    2 | 0.0267 |      - |    2480 B |        0.13 |
| &#39;Topology lookup all shards&#39;              | 25         |     149.1 ns |      4.61 ns |   0.25 ns |  0.01 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.01 |
