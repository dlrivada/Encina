
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                                    | ShardCount | Mean         | Error        | StdDev      | Ratio  | RatioSD | Rank | Gen0    | Gen1   | Allocated | Alloc Ratio |
------------------------------------------ |----------- |-------------:|-------------:|------------:|-------:|--------:|-----:|--------:|-------:|----------:|------------:|
 **'Scatter-gather all shards (sync result)'** | **3**          |   **3,141.4 ns** |    **101.46 ns** |     **5.56 ns** |   **1.00** |    **0.00** |    **3** |  **0.1984** |      **-** |    **3336 B** |        **1.00** |
 'Scatter-gather subset (3 shards)'        | 3          |   3,139.9 ns |    447.95 ns |    24.55 ns |   1.00 |    0.01 |    3 |  0.2022 |      - |    3392 B |        1.02 |
 'Scatter-gather with large results'       | 3          |  18,960.9 ns |  2,587.88 ns |   141.85 ns |   6.04 |    0.04 |    4 |  1.6785 | 0.1831 |   28368 B |        8.50 |
 'Scatter-gather single shard'             | 3          |   2,016.2 ns |     90.76 ns |     4.97 ns |   0.64 |    0.00 |    2 |  0.1297 |      - |    2176 B |        0.65 |
 'Topology lookup all shards'              | 3          |     111.8 ns |     13.59 ns |     0.74 ns |   0.04 |    0.00 |    1 |  0.0062 |      - |     104 B |        0.03 |
                                           |            |              |              |             |        |         |      |         |        |           |             |
 **'Scatter-gather all shards (sync result)'** | **25**         |  **13,831.1 ns** |    **248.54 ns** |    **13.62 ns** |  **1.000** |    **0.00** |    **4** |  **1.0376** | **0.0305** |   **17392 B** |        **1.00** |
 'Scatter-gather subset (3 shards)'        | 25         |   3,245.8 ns |    117.63 ns |     6.45 ns |  0.235 |    0.00 |    3 |  0.2098 |      - |    3568 B |        0.21 |
 'Scatter-gather with large results'       | 25         | 147,643.7 ns | 22,756.06 ns | 1,247.34 ns | 10.675 |    0.08 |    5 | 14.1602 | 7.3242 |  240680 B |       13.84 |
 'Scatter-gather single shard'             | 25         |   2,009.5 ns |    198.01 ns |    10.85 ns |  0.145 |    0.00 |    2 |  0.1373 |      - |    2352 B |        0.14 |
 'Topology lookup all shards'              | 25         |     128.0 ns |     17.17 ns |     0.94 ns |  0.009 |    0.00 |    1 |  0.0167 |      - |     280 B |        0.02 |
