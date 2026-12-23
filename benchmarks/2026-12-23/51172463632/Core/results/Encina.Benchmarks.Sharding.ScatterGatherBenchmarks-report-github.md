```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | ShardCount | Mean         | Error        | StdDev     | Ratio  | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------ |----------- |-------------:|-------------:|-----------:|-------:|--------:|-----:|--------:|-------:|----------:|------------:|
| **&#39;Scatter-gather all shards (sync result)&#39;** | **3**          |  **1,897.98 ns** |   **367.829 ns** |  **20.162 ns** |   **1.00** |    **0.00** |    **3** |  **0.1984** |      **-** |    **3336 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 3          |  1,850.74 ns |   643.467 ns |  35.271 ns |   0.98 |    0.02 |    3 |  0.2022 |      - |    3392 B |        1.02 |
| &#39;Scatter-gather with large results&#39;       | 3          | 10,929.59 ns | 5,508.836 ns | 301.958 ns |   5.76 |    0.15 |    4 |  1.6937 | 0.1984 |   28368 B |        8.50 |
| &#39;Scatter-gather single shard&#39;             | 3          |  1,202.65 ns |    71.649 ns |   3.927 ns |   0.63 |    0.01 |    2 |  0.1297 |      - |    2176 B |        0.65 |
| &#39;Topology lookup all shards&#39;              | 3          |     67.34 ns |     9.267 ns |   0.508 ns |   0.04 |    0.00 |    1 |  0.0062 |      - |     104 B |        0.03 |
|                                           |            |              |              |            |        |         |      |         |        |           |             |
| **&#39;Scatter-gather all shards (sync result)&#39;** | **25**         |  **8,689.59 ns** | **1,186.634 ns** |  **65.043 ns** |  **1.000** |    **0.00** |    **4** |  **1.0376** | **0.0305** |   **17392 B** |        **1.00** |
| &#39;Scatter-gather subset (3 shards)&#39;        | 25         |  1,897.52 ns |   253.920 ns |  13.918 ns |  0.218 |    0.00 |    3 |  0.2098 |      - |    3568 B |        0.21 |
| &#39;Scatter-gather with large results&#39;       | 25         | 88,145.89 ns | 6,816.252 ns | 373.622 ns | 10.144 |    0.08 |    5 | 14.2822 | 7.2021 |  240680 B |       13.84 |
| &#39;Scatter-gather single shard&#39;             | 25         |  1,266.50 ns |   618.976 ns |  33.928 ns |  0.146 |    0.00 |    2 |  0.1392 |      - |    2352 B |        0.14 |
| &#39;Topology lookup all shards&#39;              | 25         |     80.11 ns |    12.262 ns |   0.672 ns |  0.009 |    0.00 |    1 |  0.0167 |      - |     280 B |        0.02 |
