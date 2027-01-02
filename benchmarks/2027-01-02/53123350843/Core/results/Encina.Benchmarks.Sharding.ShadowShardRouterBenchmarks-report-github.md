```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.264 μs** | **166.929 μs** |  **9.150 μs** |  **2.193 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.249 μs | 193.344 μs | 10.598 μs |  2.474 μs |  2.96 |    4.30 |    3 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  7.411 μs | 143.949 μs |  7.890 μs |  3.355 μs |  2.66 |    3.34 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 12.038 μs | 168.670 μs |  9.245 μs | 15.132 μs |  4.32 |    4.37 |    3 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  7.200 μs | 160.649 μs |  8.806 μs |  2.724 μs |  2.58 |    3.61 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |           |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **6.112 μs** | **110.451 μs** |  **6.054 μs** |  **2.994 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  5.869 μs | 107.824 μs |  5.910 μs |  2.844 μs |  1.67 |    1.91 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  8.720 μs | 162.285 μs |  8.895 μs |  3.806 μs |  2.48 |    2.87 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  5.739 μs | 119.043 μs |  6.525 μs |  2.164 μs |  1.63 |    2.06 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  6.393 μs | 117.203 μs |  6.424 μs |  2.724 μs |  1.82 |    2.08 |    1 |     120 B |        1.07 |
