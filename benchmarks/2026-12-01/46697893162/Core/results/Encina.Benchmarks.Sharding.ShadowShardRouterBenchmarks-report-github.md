```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.88 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.227 μs** | **162.947 μs** |  **8.932 μs** | **2.200 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  7.566 μs | 157.205 μs |  8.617 μs | 2.901 μs |  2.59 |    3.39 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  8.475 μs | 144.463 μs |  7.919 μs | 4.668 μs |  2.90 |    3.28 |    3 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.011 μs | 196.498 μs | 10.771 μs | 1.949 μs |  2.74 |    4.09 |    2 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  7.701 μs | 164.024 μs |  8.991 μs | 2.866 μs |  2.64 |    3.52 |    1 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.472 μs** | **117.361 μs** |  **6.433 μs** | **4.602 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 16.169 μs | 370.321 μs | 20.299 μs | 5.656 μs |  3.35 |    4.53 |    2 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.015 μs | 103.533 μs |  5.675 μs | 6.745 μs |  1.87 |    1.56 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.157 μs | 106.984 μs |  5.864 μs | 4.360 μs |  1.48 |    1.45 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  6.982 μs | 107.357 μs |  5.885 μs | 4.366 μs |  1.45 |    1.45 |    1 |      64 B |        1.14 |
