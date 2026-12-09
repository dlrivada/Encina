```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.731 μs** | **150.494 μs** |  **8.249 μs** | **3.185 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  7.688 μs | 148.929 μs |  8.163 μs | 3.136 μs |  1.88 |    2.25 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 11.298 μs | 230.870 μs | 12.655 μs | 4.208 μs |  2.77 |    3.45 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  7.661 μs | 157.718 μs |  8.645 μs | 2.714 μs |  1.88 |    2.36 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  9.337 μs | 193.147 μs | 10.587 μs | 3.426 μs |  2.29 |    2.88 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.678 μs** | **136.449 μs** |  **7.479 μs** | **3.556 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.554 μs | 133.165 μs |  7.299 μs | 3.527 μs |  1.66 |    1.80 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.772 μs | 161.106 μs |  8.831 μs | 4.789 μs |  2.14 |    2.22 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.194 μs | 130.627 μs |  7.160 μs | 3.236 μs |  1.58 |    1.76 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  7.838 μs | 133.731 μs |  7.330 μs | 3.788 μs |  1.72 |    1.83 |    1 |     120 B |        1.07 |
