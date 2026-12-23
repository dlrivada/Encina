```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.968 μs** | **157.953 μs** |  **8.658 μs** | **3.156 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 10.914 μs | 250.526 μs | 13.732 μs | 3.056 μs |  2.66 |    3.66 |    3 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.051 μs | 151.502 μs |  8.304 μs | 4.519 μs |  2.21 |    2.38 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.202 μs | 163.253 μs |  8.948 μs | 3.146 μs |  2.00 |    2.45 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  7.831 μs | 149.049 μs |  8.170 μs | 3.326 μs |  1.91 |    2.26 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.527 μs** | **133.569 μs** |  **7.321 μs** | **3.446 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  8.145 μs | 155.805 μs |  8.540 μs | 3.416 μs |  1.82 |    2.10 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  8.957 μs | 133.706 μs |  7.329 μs | 5.020 μs |  2.00 |    1.93 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.321 μs | 130.880 μs |  7.174 μs | 3.416 μs |  1.63 |    1.79 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  7.875 μs | 133.811 μs |  7.335 μs | 3.847 μs |  1.76 |    1.86 |    1 |     120 B |        1.07 |
