
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                                    | ShardCount | Mean         | Error       | StdDev    | Ratio  | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
------------------------------------------ |----------- |-------------:|------------:|----------:|-------:|--------:|-----:|--------:|-------:|----------:|------------:|
 **'Scatter-gather all shards (sync result)'** | **3**          |   **3,211.2 ns** |   **384.64 ns** |  **21.08 ns** |   **1.00** |    **0.00** |    **3** |  **0.1984** |      **-** |    **3336 B** |        **1.00** |
 'Scatter-gather subset (3 shards)'        | 3          |   3,310.5 ns |   124.60 ns |   6.83 ns |   1.03 |    0.01 |    3 |  0.2022 |      - |    3392 B |        1.02 |
 'Scatter-gather with large results'       | 3          |  20,656.7 ns | 3,549.94 ns | 194.58 ns |   6.43 |    0.06 |    4 |  1.6785 | 0.1831 |   28368 B |        8.50 |
 'Scatter-gather single shard'             | 3          |   2,170.7 ns |   284.22 ns |  15.58 ns |   0.68 |    0.01 |    2 |  0.1297 |      - |    2176 B |        0.65 |
 'Topology lookup all shards'              | 3          |     132.6 ns |     3.39 ns |   0.19 ns |   0.04 |    0.00 |    1 |  0.0062 |      - |     104 B |        0.03 |
                                           |            |              |             |           |        |         |      |         |        |           |             |
 **'Scatter-gather all shards (sync result)'** | **25**         |  **15,013.6 ns** | **1,786.19 ns** |  **97.91 ns** |  **1.000** |    **0.00** |    **4** |  **1.0376** | **0.0305** |   **17392 B** |        **1.00** |
 'Scatter-gather subset (3 shards)'        | 25         |   3,417.9 ns |    38.31 ns |   2.10 ns |  0.228 |    0.00 |    3 |  0.2098 |      - |    3568 B |        0.21 |
 'Scatter-gather with large results'       | 25         | 167,330.4 ns | 3,233.87 ns | 177.26 ns | 11.146 |    0.06 |    5 | 14.1602 | 7.3242 |  240680 B |       13.84 |
 'Scatter-gather single shard'             | 25         |   2,145.6 ns |   137.70 ns |   7.55 ns |  0.143 |    0.00 |    2 |  0.1373 |      - |    2352 B |        0.14 |
 'Topology lookup all shards'              | 25         |     138.8 ns |    14.71 ns |   0.81 ns |  0.009 |    0.00 |    1 |  0.0167 |      - |     280 B |        0.02 |
