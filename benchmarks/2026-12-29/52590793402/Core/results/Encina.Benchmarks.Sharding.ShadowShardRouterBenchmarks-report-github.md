```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **10.372 μs** | **236.082 μs** | **12.940 μs** | **3.826 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  7.448 μs | 156.257 μs |  8.565 μs | 3.085 μs |  1.98 |    2.83 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  7.661 μs | 145.611 μs |  7.981 μs | 3.475 μs |  2.04 |    2.71 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  6.610 μs | 140.760 μs |  7.716 μs | 2.444 μs |  1.76 |    2.53 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  6.833 μs | 148.255 μs |  8.126 μs | 2.343 μs |  1.82 |    2.66 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **6.613 μs** | **119.833 μs** |  **6.568 μs** | **3.105 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  9.521 μs | 180.529 μs |  9.895 μs | 4.137 μs |  2.49 |    2.90 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  7.475 μs | 109.421 μs |  5.998 μs | 4.456 μs |  1.96 |    1.89 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  6.547 μs | 119.725 μs |  6.563 μs | 2.924 μs |  1.71 |    1.94 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  8.607 μs | 163.422 μs |  8.958 μs | 3.856 μs |  2.25 |    2.62 |    2 |     120 B |        1.07 |
