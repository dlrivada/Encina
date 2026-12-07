```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **9.758 μs** | **217.376 μs** | **11.915 μs** |  **3.085 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.272 μs | 158.661 μs |  8.697 μs |  3.337 μs |  2.04 |    2.51 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 16.153 μs | 168.323 μs |  9.226 μs | 20.769 μs |  3.99 |    3.39 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.953 μs | 170.233 μs |  9.331 μs |  3.687 μs |  2.21 |    2.70 |    1 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  9.848 μs | 198.927 μs | 10.904 μs |  4.128 μs |  2.43 |    3.11 |    1 |      64 B |        1.14 |
|                                          |            |           |            |           |           |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **16.378 μs** | **392.135 μs** | **21.494 μs** |  **4.018 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 11.131 μs | 222.769 μs | 12.211 μs |  4.619 μs |  1.96 |    2.52 |    3 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 10.530 μs | 139.255 μs |  7.633 μs |  6.442 μs |  1.85 |    1.82 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 11.241 μs | 214.180 μs | 11.740 μs |  4.588 μs |  1.98 |    2.46 |    3 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  9.090 μs | 156.857 μs |  8.598 μs |  4.338 μs |  1.60 |    1.85 |    1 |      64 B |        1.14 |
