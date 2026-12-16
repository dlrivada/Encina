```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev       | Ratio  | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|-------------:|-------:|--------:|-----:|--------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |  **1,923.33 ns** |    **132.53 ns** |     **7.264 ns** |   **1.00** |    **0.00** |    **3** |  **0.1984** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |  1,789.06 ns |  1,462.57 ns |    80.168 ns |   0.93 |    0.04 |    3 |  0.2022 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          | 11,475.07 ns |  2,896.17 ns |   158.749 ns |   5.97 |    0.07 |    4 |  1.6937 | 0.1984 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |  1,292.77 ns |  1,405.50 ns |    77.040 ns |   0.67 |    0.03 |    2 |  0.1297 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |     69.74 ns |     24.02 ns |     1.317 ns |   0.04 |    0.00 |    1 |  0.0062 |      - |     104 B |        0.03 |
|                                           |            |              |              |              |        |         |      |         |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **8,051.90 ns** |  **3,434.43 ns** |   **188.253 ns** |  **1.000** |    **0.00** |    **4** |  **1.0376** | **0.0305** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |  1,946.51 ns |    693.09 ns |    37.990 ns |  0.242 |    0.01 |    3 |  0.2117 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 85,256.53 ns | 50,217.01 ns | 2,752.564 ns | 10.592 |    0.36 |    5 | 14.2822 | 7.2021 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |  1,187.43 ns |    164.80 ns |     9.033 ns |  0.148 |    0.00 |    2 |  0.1392 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     75.90 ns |     63.40 ns |     3.475 ns |  0.009 |    0.00 |    1 |  0.0167 |      - |     280 B |        0.02 |
