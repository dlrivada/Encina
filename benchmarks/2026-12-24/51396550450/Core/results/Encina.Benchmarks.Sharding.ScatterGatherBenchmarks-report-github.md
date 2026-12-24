```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean          | Error        | StdDev     | Ratio  | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |--------------:|-------------:|-----------:|-------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |   **2,094.95 ns** |   **131.972 ns** |   **7.234 ns** |   **1.00** |    **0.00** |    **3** | **0.0381** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |   2,119.36 ns |   283.024 ns |  15.514 ns |   1.01 |    0.01 |    3 | 0.0381 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          |  14,479.48 ns |   448.093 ns |  24.561 ns |   6.91 |    0.02 |    4 | 0.3357 | 0.0458 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |   1,303.07 ns |    46.219 ns |   2.533 ns |   0.62 |    0.00 |    2 | 0.0248 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |      85.80 ns |     7.336 ns |   0.402 ns |   0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
|                                           |            |               |              |            |        |         |      |        |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **10,463.47 ns** | **1,806.576 ns** |  **99.025 ns** |  **1.000** |    **0.00** |    **4** | **0.1984** |      **-** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |   2,201.80 ns |    78.778 ns |   4.318 ns |  0.210 |    0.00 |    3 | 0.0420 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 121,794.39 ns | 4,171.058 ns | 228.630 ns | 11.641 |    0.10 |    5 | 2.8076 | 1.5869 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |   1,330.62 ns |    52.937 ns |   2.902 ns |  0.127 |    0.00 |    2 | 0.0267 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     101.98 ns |     3.494 ns |   0.192 ns |  0.010 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.02 |
