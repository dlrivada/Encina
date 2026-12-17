```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **6.720 μs** | **163.980 μs** |  **8.988 μs** | **1.787 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  7.311 μs | 175.308 μs |  9.609 μs | 2.218 μs |  3.41 |    5.19 |    3 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 10.550 μs | 211.980 μs | 11.619 μs | 4.016 μs |  4.92 |    6.54 |    4 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  6.183 μs | 116.609 μs |  6.392 μs | 2.571 μs |  2.89 |    3.66 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  9.153 μs | 176.398 μs |  9.669 μs | 3.615 μs |  4.27 |    5.51 |    4 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **6.965 μs** | **102.639 μs** |  **5.626 μs** | **4.201 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  5.649 μs |  90.793 μs |  4.977 μs | 3.251 μs |  1.17 |    1.15 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  7.939 μs | 105.945 μs |  5.807 μs | 5.003 μs |  1.64 |    1.41 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  6.991 μs | 103.089 μs |  5.651 μs | 4.212 μs |  1.44 |    1.33 |    2 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  7.451 μs | 109.677 μs |  6.012 μs | 4.496 μs |  1.54 |    1.42 |    2 |     120 B |        1.07 |
