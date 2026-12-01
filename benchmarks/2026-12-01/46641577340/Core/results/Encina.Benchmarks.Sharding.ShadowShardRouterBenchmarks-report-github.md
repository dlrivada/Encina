```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **6.340 μs** | **134.780 μs** |  **7.388 μs** | **2.404 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 7.995 μs | 183.467 μs | 10.056 μs | 2.594 μs |  2.81 |    3.99 |    2 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 7.241 μs | 139.490 μs |  7.646 μs | 3.105 μs |  2.54 |    3.16 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 9.768 μs | 231.641 μs | 12.697 μs | 2.693 μs |  3.43 |    5.00 |    2 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 6.627 μs | 142.696 μs |  7.822 μs | 2.574 μs |  2.33 |    3.14 |    1 |      64 B |        1.14 |
|                                          |            |          |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **6.256 μs** | **106.969 μs** |  **5.863 μs** | **3.295 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 6.193 μs | 112.012 μs |  6.140 μs | 2.804 μs |  1.62 |    1.81 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 7.161 μs | 109.224 μs |  5.987 μs | 3.876 μs |  1.88 |    1.86 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 6.039 μs | 101.669 μs |  5.573 μs | 3.034 μs |  1.58 |    1.68 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 6.390 μs | 106.721 μs |  5.850 μs | 3.225 μs |  1.67 |    1.77 |    1 |      64 B |        1.14 |
