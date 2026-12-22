
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.94GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

 Method                                    | ShardCount | Mean          | Error         | StdDev       | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
------------------------------------------ |----------- |--------------:|--------------:|-------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
 **'Scatter-gather all shards (sync result)'** | **3**          |   **2,064.47 ns** |      **39.94 ns** |     **2.189 ns** |  **1.00** |    **0.00** |    **3** | **0.0381** |      **-** |    **3336 B** |        **1.00** |
 'Scatter-gather subset (3 shards)'        | 3          |   2,083.18 ns |     197.34 ns |    10.817 ns |  1.01 |    0.00 |    3 | 0.0381 |      - |    3392 B |        1.02 |
 'Scatter-gather with large results'       | 3          |  14,651.96 ns |  10,760.47 ns |   589.818 ns |  7.10 |    0.25 |    4 | 0.3357 | 0.0458 |   28368 B |        8.50 |
 'Scatter-gather single shard'             | 3          |   1,265.17 ns |     880.96 ns |    48.288 ns |  0.61 |    0.02 |    2 | 0.0248 |      - |    2176 B |        0.65 |
 'Topology lookup all shards'              | 3          |      82.54 ns |      41.11 ns |     2.253 ns |  0.04 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.03 |
                                           |            |               |               |              |       |         |      |        |        |           |             |
 **'Scatter-gather all shards (sync result)'** | **25**         |  **10,475.94 ns** |   **7,392.19 ns** |   **405.191 ns** |  **1.00** |    **0.00** |    **4** | **0.1984** |      **-** |   **17392 B** |        **1.00** |
 'Scatter-gather subset (3 shards)'        | 25         |   2,233.51 ns |   3,763.41 ns |   206.285 ns |  0.21 |    0.02 |    3 | 0.0420 |      - |    3568 B |        0.21 |
 'Scatter-gather with large results'       | 25         | 122,343.63 ns | 134,086.13 ns | 7,349.713 ns | 11.69 |    0.73 |    5 | 2.6855 | 1.4648 |  240680 B |       13.84 |
 'Scatter-gather single shard'             | 25         |   1,306.38 ns |     167.52 ns |     9.183 ns |  0.12 |    0.00 |    2 | 0.0267 |      - |    2352 B |        0.14 |
 'Topology lookup all shards'              | 25         |     104.83 ns |      25.68 ns |     1.408 ns |  0.01 |    0.00 |    1 | 0.0033 |      - |     280 B |        0.02 |
