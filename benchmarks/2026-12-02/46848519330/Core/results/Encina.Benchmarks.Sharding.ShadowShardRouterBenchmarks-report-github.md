```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.91 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.147 μs** | **158.859 μs** |  **8.708 μs** |  **2.775 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  7.470 μs | 154.753 μs |  8.483 μs |  2.867 μs |  2.71 |    3.80 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 13.576 μs | 132.330 μs |  7.253 μs | 15.251 μs |  4.93 |    4.54 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 16.922 μs | 401.408 μs | 22.003 μs |  5.040 μs |  6.14 |    9.52 |    3 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.625 μs | 192.603 μs | 10.557 μs |  3.135 μs |  3.13 |    4.63 |    1 |      64 B |        1.14 |
|                                          |            |           |            |           |           |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **6.647 μs** | **103.107 μs** |  **5.652 μs** |  **3.820 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  6.463 μs | 101.435 μs |  5.560 μs |  3.743 μs |  1.45 |    1.42 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.350 μs | 109.552 μs |  6.005 μs |  6.431 μs |  2.10 |    1.70 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  6.878 μs | 110.146 μs |  6.037 μs |  4.264 μs |  1.55 |    1.53 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  7.304 μs | 103.140 μs |  5.653 μs |  4.449 μs |  1.64 |    1.49 |    1 |      64 B |        1.14 |
