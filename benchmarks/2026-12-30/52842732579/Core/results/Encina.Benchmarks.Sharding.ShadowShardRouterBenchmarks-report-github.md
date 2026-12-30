```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.888 μs** | **177.708 μs** |  **9.741 μs** | **2.567 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  7.370 μs | 161.556 μs |  8.855 μs | 2.289 μs |  2.33 |    3.22 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 13.117 μs | 326.658 μs | 17.905 μs | 3.346 μs |  4.16 |    6.35 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  7.024 μs | 148.357 μs |  8.132 μs | 2.482 μs |  2.23 |    2.98 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.789 μs | 203.907 μs | 11.177 μs | 2.404 μs |  2.78 |    4.02 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.596 μs** | **108.195 μs** |  **5.931 μs** | **5.118 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 10.092 μs | 194.124 μs | 10.641 μs | 4.384 μs |  1.91 |    2.20 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 10.415 μs | 165.217 μs |  9.056 μs | 6.252 μs |  1.97 |    1.97 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  6.641 μs | 105.321 μs |  5.773 μs | 3.495 μs |  1.26 |    1.25 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  7.717 μs | 106.289 μs |  5.826 μs | 4.364 μs |  1.46 |    1.32 |    2 |     120 B |        1.07 |
