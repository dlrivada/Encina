```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **11.358 μs** | **287.022 μs** | **15.733 μs** | **2.709 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.448 μs | 183.619 μs | 10.065 μs | 3.397 μs |  2.66 |    3.80 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 13.358 μs | 321.714 μs | 17.634 μs | 3.662 μs |  4.20 |    6.51 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.294 μs | 190.223 μs | 10.427 μs | 2.754 μs |  2.61 |    3.89 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  7.482 μs | 155.568 μs |  8.527 μs | 3.405 μs |  2.35 |    3.26 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **6.886 μs** |  **95.211 μs** |  **5.219 μs** | **4.419 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  8.665 μs | 161.086 μs |  8.830 μs | 3.805 μs |  1.74 |    1.89 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  8.675 μs | 107.688 μs |  5.903 μs | 5.747 μs |  1.74 |    1.41 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  8.136 μs | 149.855 μs |  8.214 μs | 3.737 μs |  1.63 |    1.76 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  8.192 μs | 133.085 μs |  7.295 μs | 4.574 μs |  1.64 |    1.61 |    1 |     120 B |        1.07 |
