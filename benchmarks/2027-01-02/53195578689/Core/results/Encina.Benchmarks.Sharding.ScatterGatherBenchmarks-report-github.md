```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.51GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.24 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,224.46 ns** |   **108.018 ns** |   **5.921 ns** |  **1.00** |    **0.00** |    **3** | **0.0381** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,192.43 ns |    86.304 ns |   4.731 ns |  0.99 |    0.00 |    3 | 0.0381 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  14,761.63 ns | 1,431.950 ns |  78.490 ns |  6.64 |    0.03 |    4 | 0.3357 | 0.0458 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,306.49 ns |    51.632 ns |   2.830 ns |  0.59 |    0.00 |    2 | 0.0248 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |      86.12 ns |     2.893 ns |   0.159 ns |  0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |               |              |            |       |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **10,747.83 ns** |   **960.118 ns** |  **52.627 ns** |  **1.00** |    **0.00** |    **4** | **0.1984** |      **-** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,238.56 ns |   400.580 ns |  21.957 ns |  0.21 |    0.00 |    3 | 0.0420 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 115,995.04 ns | 5,058.684 ns | 277.284 ns | 10.79 |    0.05 |    5 | 2.8076 | 1.5869 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,342.67 ns |   128.320 ns |   7.034 ns |  0.12 |    0.00 |    2 | 0.0267 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     109.52 ns |     6.373 ns |   0.349 ns |  0.01 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.02 |
