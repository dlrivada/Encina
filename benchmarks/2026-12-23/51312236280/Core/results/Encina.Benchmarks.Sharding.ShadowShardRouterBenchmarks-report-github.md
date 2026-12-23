```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.565 μs** | **169.346 μs** |  **9.282 μs** | **2.504 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  6.577 μs | 141.946 μs |  7.781 μs | 2.414 μs |  2.14 |    2.92 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 11.678 μs | 263.296 μs | 14.432 μs | 3.846 μs |  3.80 |    5.36 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  6.440 μs | 142.528 μs |  7.812 μs | 2.233 μs |  2.10 |    2.91 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  6.820 μs | 148.156 μs |  8.121 μs | 2.563 μs |  2.22 |    3.04 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.491 μs** | **147.538 μs** |  **8.087 μs** | **3.065 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.097 μs | 126.518 μs |  6.935 μs | 3.275 μs |  1.83 |    2.07 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  7.478 μs | 110.820 μs |  6.074 μs | 4.006 μs |  1.93 |    1.92 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  6.894 μs | 140.471 μs |  7.700 μs | 2.554 μs |  1.78 |    2.22 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  6.036 μs | 111.845 μs |  6.131 μs | 2.744 μs |  1.55 |    1.81 |    1 |     120 B |        1.07 |
