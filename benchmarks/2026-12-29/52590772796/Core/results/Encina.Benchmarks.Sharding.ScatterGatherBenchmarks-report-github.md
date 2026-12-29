```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,303.47 ns** |    **86.896 ns** |   **4.763 ns** |  **1.00** |    **0.00** |    **3** | **0.0381** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,373.26 ns |   356.321 ns |  19.531 ns |  1.03 |    0.01 |    3 | 0.0381 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  15,846.45 ns | 1,595.744 ns |  87.468 ns |  6.88 |    0.04 |    4 | 0.3357 | 0.0305 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,391.34 ns |   213.521 ns |  11.704 ns |  0.60 |    0.00 |    2 | 0.0248 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |      91.94 ns |     4.665 ns |   0.256 ns |  0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |               |              |            |       |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **11,297.77 ns** |   **544.466 ns** |  **29.844 ns** |  **1.00** |    **0.00** |    **4** | **0.1984** |      **-** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,339.45 ns |   251.158 ns |  13.767 ns |  0.21 |    0.00 |    3 | 0.0420 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 169,634.45 ns | 4,827.774 ns | 264.627 ns | 15.01 |    0.04 |    5 | 2.6855 | 1.4648 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,413.52 ns |   218.411 ns |  11.972 ns |  0.13 |    0.00 |    2 | 0.0267 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     121.32 ns |    31.323 ns |   1.717 ns |  0.01 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.02 |
