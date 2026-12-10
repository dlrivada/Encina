```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **9.351 μs** | **184.059 μs** | **10.089 μs** | **3.697 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 12.884 μs | 262.775 μs | 14.404 μs | 4.678 μs |  2.65 |    3.30 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 10.556 μs | 167.876 μs |  9.202 μs | 5.410 μs |  2.17 |    2.25 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 14.641 μs | 298.212 μs | 16.346 μs | 6.192 μs |  3.01 |    3.74 |    3 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  9.698 μs | 189.530 μs | 10.389 μs | 4.368 μs |  1.99 |    2.40 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **12.334 μs** | **225.963 μs** | **12.386 μs** | **5.531 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  8.072 μs | 139.938 μs |  7.670 μs | 4.138 μs |  1.14 |    1.24 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.819 μs | 138.881 μs |  7.613 μs | 5.651 μs |  1.39 |    1.31 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  8.269 μs | 134.659 μs |  7.381 μs | 4.098 μs |  1.17 |    1.21 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 11.381 μs | 170.895 μs |  9.367 μs | 7.123 μs |  1.61 |    1.58 |    3 |     120 B |        1.07 |
