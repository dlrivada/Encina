```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.39 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **9.311 μs** | **197.875 μs** | **10.846 μs** | **3.316 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  9.120 μs | 194.710 μs | 10.673 μs | 3.236 μs |  2.15 |    2.84 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 10.570 μs | 203.191 μs | 11.138 μs | 4.499 μs |  2.49 |    3.04 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  7.638 μs | 145.901 μs |  7.997 μs | 3.106 μs |  1.80 |    2.18 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.008 μs | 154.000 μs |  8.441 μs | 3.326 μs |  1.89 |    2.30 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **8.934 μs** | **177.994 μs** |  **9.756 μs** | **3.457 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.684 μs | 134.615 μs |  7.379 μs | 3.667 μs |  1.68 |    1.87 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 12.073 μs | 203.163 μs | 11.136 μs | 6.342 μs |  2.64 |    2.86 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.447 μs | 130.699 μs |  7.164 μs | 3.376 μs |  1.63 |    1.82 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 11.024 μs | 225.631 μs | 12.368 μs | 4.499 μs |  2.41 |    3.02 |    2 |     120 B |        1.07 |
