```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.35 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **16.784 μs** | **452.971 μs** | **24.829 μs** | **2.956 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.928 μs | 189.782 μs | 10.403 μs | 3.839 μs |  2.60 |    3.73 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.687 μs | 189.523 μs | 10.388 μs | 4.650 μs |  2.82 |    3.82 |    1 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.674 μs | 190.462 μs | 10.440 μs | 3.392 μs |  2.53 |    3.72 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  9.368 μs | 199.525 μs | 10.937 μs | 3.931 μs |  2.73 |    3.92 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.902 μs** | **123.995 μs** |  **6.797 μs** | **4.665 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.997 μs | 123.704 μs |  6.781 μs | 4.325 μs |  1.54 |    1.52 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 10.595 μs | 152.410 μs |  8.354 μs | 6.371 μs |  2.04 |    1.91 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  8.008 μs | 136.756 μs |  7.496 μs | 3.964 μs |  1.54 |    1.63 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 10.868 μs | 188.230 μs | 10.318 μs | 5.549 μs |  2.10 |    2.24 |    2 |     120 B |        1.07 |
