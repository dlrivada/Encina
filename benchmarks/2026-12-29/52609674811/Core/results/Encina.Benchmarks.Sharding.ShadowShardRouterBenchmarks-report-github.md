```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.36 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **8.083 μs** | **181.916 μs** |  **9.971 μs** |  **3.109 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  9.593 μs | 220.163 μs | 12.068 μs |  3.396 μs |  3.22 |    4.94 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 12.066 μs | 259.920 μs | 14.247 μs |  4.761 μs |  4.05 |    5.92 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.016 μs | 173.046 μs |  9.485 μs |  3.201 μs |  2.69 |    3.94 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 18.248 μs | 340.935 μs | 18.688 μs |  9.173 μs |  6.12 |    8.10 |    3 |     120 B |        1.07 |
|                                          |            |           |            |           |           |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **8.303 μs** | **121.166 μs** |  **6.641 μs** |  **4.923 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  8.680 μs | 130.030 μs |  7.127 μs |  5.314 μs |  1.49 |    1.37 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 17.286 μs | 220.840 μs | 12.105 μs | 17.274 μs |  2.96 |    2.45 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.788 μs | 125.089 μs |  6.857 μs |  4.516 μs |  1.33 |    1.30 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  8.766 μs | 110.464 μs |  6.055 μs |  6.110 μs |  1.50 |    1.23 |    1 |     120 B |        1.07 |
