```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **12.809 μs** | **315.994 μs** | **17.321 μs** | **2.935 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  6.490 μs | 133.347 μs |  7.309 μs | 2.584 μs |  1.61 |    2.13 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  7.298 μs | 132.746 μs |  7.276 μs | 3.365 μs |  1.81 |    2.19 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  6.797 μs | 147.036 μs |  8.060 μs | 2.503 μs |  1.69 |    2.32 |    1 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  6.693 μs | 139.051 μs |  7.622 μs | 2.684 μs |  1.66 |    2.22 |    1 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **6.279 μs** | **111.624 μs** |  **6.118 μs** | **2.964 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  6.476 μs | 113.978 μs |  6.248 μs | 2.874 μs |  1.74 |    1.90 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  7.545 μs | 115.093 μs |  6.309 μs | 4.187 μs |  2.03 |    1.99 |    1 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.414 μs |  89.724 μs |  4.918 μs | 6.490 μs |  1.99 |    1.69 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  6.226 μs | 100.444 μs |  5.506 μs | 3.255 μs |  1.67 |    1.71 |    1 |      64 B |        1.14 |
