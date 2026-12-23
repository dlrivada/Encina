```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **6.650 μs** | **145.591 μs** | **7.980 μs** | **2.153 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  6.854 μs | 150.010 μs | 8.223 μs | 2.354 μs |  2.39 |    3.23 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  8.363 μs | 171.483 μs | 9.400 μs | 3.285 μs |  2.91 |    3.74 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  6.934 μs | 151.152 μs | 8.285 μs | 2.444 μs |  2.41 |    3.25 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  6.683 μs | 142.667 μs | 7.820 μs | 2.544 μs |  2.33 |    3.09 |    1 |     120 B |        1.07 |
|                                          |            |           |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **5.932 μs** | **104.559 μs** | **5.731 μs** | **2.734 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 10.032 μs | 143.232 μs | 7.851 μs | 9.585 μs |  2.82 |    2.63 |    4 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  7.651 μs | 119.255 μs | 6.537 μs | 4.436 μs |  2.15 |    2.13 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  5.695 μs | 106.438 μs | 5.834 μs | 2.524 μs |  1.60 |    1.81 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  6.790 μs | 113.558 μs | 6.224 μs | 3.625 μs |  1.91 |    1.99 |    2 |     120 B |        1.07 |
