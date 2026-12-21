```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.765 μs** | **156.051 μs** |  **8.554 μs** | **3.584 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  7.409 μs | 169.098 μs |  9.269 μs | 2.087 μs |  2.00 |    2.90 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  7.963 μs | 164.968 μs |  9.042 μs | 2.744 μs |  2.15 |    2.89 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  5.785 μs | 135.513 μs |  7.428 μs | 1.589 μs |  1.56 |    2.31 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.007 μs | 189.378 μs | 10.380 μs | 2.749 μs |  2.16 |    3.22 |    3 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **6.004 μs** |  **96.629 μs** |  **5.297 μs** | **3.368 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.003 μs | 115.858 μs |  6.351 μs | 3.961 μs |  1.80 |    1.86 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  8.451 μs | 115.840 μs |  6.350 μs | 5.933 μs |  2.18 |    1.97 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 11.721 μs | 214.111 μs | 11.736 μs | 5.362 μs |  3.02 |    3.35 |    2 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  7.011 μs | 110.087 μs |  6.034 μs | 4.376 μs |  1.81 |    1.79 |    1 |     120 B |        1.07 |
