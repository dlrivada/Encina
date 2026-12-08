```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.726 μs** | **149.075 μs** |  **8.171 μs** |  **3.764 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.415 μs | 148.021 μs |  8.114 μs |  5.631 μs |  2.13 |    2.50 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.985 μs | 202.139 μs | 11.080 μs |  4.366 μs |  2.53 |    3.29 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 10.834 μs | 161.711 μs |  8.864 μs | 10.326 μs |  2.75 |    2.89 |    2 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  9.463 μs | 153.111 μs |  8.393 μs |  6.031 μs |  2.40 |    2.66 |    2 |      64 B |        1.14 |
|                                          |            |           |            |           |           |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **6.922 μs** | **104.803 μs** |  **5.745 μs** |  **4.080 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.544 μs | 112.522 μs |  6.168 μs |  4.465 μs |  1.60 |    1.50 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  8.858 μs | 111.878 μs |  6.132 μs |  5.627 μs |  1.88 |    1.58 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  8.368 μs | 141.637 μs |  7.764 μs |  4.367 μs |  1.77 |    1.82 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  7.467 μs | 109.944 μs |  6.026 μs |  4.348 μs |  1.58 |    1.47 |    1 |      64 B |        1.14 |
