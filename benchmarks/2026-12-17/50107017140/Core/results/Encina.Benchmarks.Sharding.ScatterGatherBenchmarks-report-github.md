```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error         | StdDev       | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|--------------:|-------------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,035.07 ns** |    **450.096 ns** |    **24.671 ns** |   **1.00** |    **0.00** |    **3** | **0.0381** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,048.58 ns |    258.206 ns |    14.153 ns |   1.01 |    0.01 |    3 | 0.0381 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  13,377.94 ns |  2,201.633 ns |   120.679 ns |   6.57 |    0.09 |    4 | 0.3357 | 0.0458 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,239.86 ns |    133.270 ns |     7.305 ns |   0.61 |    0.01 |    2 | 0.0248 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |      82.29 ns |     14.495 ns |     0.794 ns |   0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |               |               |              |        |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **10,149.07 ns** |  **1,964.631 ns** |   **107.688 ns** |  **1.000** |    **0.00** |    **4** | **0.1984** |      **-** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,068.55 ns |    341.094 ns |    18.697 ns |  0.204 |    0.00 |    3 | 0.0420 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 106,189.54 ns | 20,308.724 ns | 1,113.190 ns | 10.464 |    0.13 |    5 | 2.8076 | 1.5869 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,246.30 ns |    394.640 ns |    21.632 ns |  0.123 |    0.00 |    2 | 0.0267 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |      92.07 ns |      8.189 ns |     0.449 ns |  0.009 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.02 |
