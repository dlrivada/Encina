```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.42 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **5.592 μs** | **135.814 μs** |  **7.444 μs** | **1.592 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  5.578 μs | 131.241 μs |  7.194 μs | 1.983 μs |  3.15 |    4.81 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  8.910 μs | 214.609 μs | 11.763 μs | 2.754 μs |  5.04 |    7.83 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.794 μs | 193.975 μs | 10.632 μs | 3.065 μs |  4.97 |    7.22 |    2 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  5.452 μs | 126.194 μs |  6.917 μs | 1.943 μs |  3.08 |    4.64 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **5.635 μs** | **111.427 μs** |  **6.108 μs** | **2.995 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  4.995 μs | 107.880 μs |  5.913 μs | 1.953 μs |  1.98 |    2.93 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  7.699 μs | 119.198 μs |  6.534 μs | 4.908 μs |  3.05 |    3.63 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 12.263 μs | 310.831 μs | 17.038 μs | 2.804 μs |  4.85 |    8.12 |    4 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  9.581 μs | 224.926 μs | 12.329 μs | 3.295 μs |  3.79 |    5.98 |    4 |     120 B |        1.07 |
