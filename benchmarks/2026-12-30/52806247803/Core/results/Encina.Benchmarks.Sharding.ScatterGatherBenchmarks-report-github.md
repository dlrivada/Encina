```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.2 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error         | StdDev       | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|--------------:|-------------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,071.64 ns** |    **481.745 ns** |    **26.406 ns** |   **1.00** |    **0.00** |    **3** | **0.0381** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,099.93 ns |     40.998 ns |     2.247 ns |   1.01 |    0.01 |    3 | 0.0381 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  16,220.95 ns |  3,228.806 ns |   176.982 ns |   7.83 |    0.11 |    4 | 0.3357 | 0.0305 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,261.98 ns |    193.722 ns |    10.619 ns |   0.61 |    0.01 |    2 | 0.0248 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |      82.33 ns |      5.183 ns |     0.284 ns |   0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |               |               |              |        |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |   **9,930.39 ns** |  **2,082.668 ns** |   **114.158 ns** |  **1.000** |    **0.00** |    **4** | **0.1984** |      **-** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,121.02 ns |     17.085 ns |     0.936 ns |  0.214 |    0.00 |    3 | 0.0420 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 111,908.70 ns | 19,989.085 ns | 1,095.669 ns | 11.270 |    0.15 |    5 | 2.8076 | 1.5869 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,337.87 ns |     78.342 ns |     4.294 ns |  0.135 |    0.00 |    2 | 0.0267 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |      98.12 ns |     33.272 ns |     1.824 ns |  0.010 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.02 |
