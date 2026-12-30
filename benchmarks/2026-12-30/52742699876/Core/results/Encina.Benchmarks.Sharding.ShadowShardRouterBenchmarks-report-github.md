```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **6.740 μs** | **182.919 μs** | **10.026 μs** | **1.362 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 6.293 μs | 166.711 μs |  9.138 μs | 1.413 μs |  5.47 |   10.19 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 6.222 μs | 148.825 μs |  8.158 μs | 2.273 μs |  5.41 |    9.33 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 5.689 μs | 146.654 μs |  8.039 μs | 1.382 μs |  4.94 |    9.02 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 5.972 μs | 149.824 μs |  8.212 μs | 1.803 μs |  5.19 |    9.28 |    2 |     120 B |        1.07 |
|                                          |            |          |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **5.722 μs** | **110.790 μs** |  **6.073 μs** | **2.624 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 6.613 μs | 113.320 μs |  6.211 μs | 3.255 μs |  2.22 |    2.49 |    4 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 8.890 μs | 166.398 μs |  9.121 μs | 4.467 μs |  2.99 |    3.57 |    5 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 4.701 μs | 109.171 μs |  5.984 μs | 1.743 μs |  1.58 |    2.23 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 5.098 μs | 111.908 μs |  6.134 μs | 1.703 μs |  1.71 |    2.32 |    2 |     120 B |        1.07 |
