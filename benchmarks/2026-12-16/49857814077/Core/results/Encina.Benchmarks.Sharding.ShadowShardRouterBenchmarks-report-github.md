```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **10.593 μs** | **240.583 μs** | **13.187 μs** | **3.206 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  7.657 μs | 155.866 μs |  8.544 μs | 2.815 μs |  1.82 |    2.35 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.023 μs | 153.307 μs |  8.403 μs | 4.368 μs |  2.15 |    2.43 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  7.671 μs | 149.874 μs |  8.215 μs | 3.206 μs |  1.82 |    2.29 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  7.835 μs | 154.295 μs |  8.457 μs | 3.286 μs |  1.86 |    2.35 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.754 μs** | **136.307 μs** |  **7.471 μs** | **3.587 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  9.464 μs | 194.751 μs | 10.675 μs | 3.386 μs |  2.03 |    2.48 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.004 μs | 133.186 μs |  7.300 μs | 4.859 μs |  1.93 |    1.84 |    1 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  8.366 μs | 167.833 μs |  9.199 μs | 3.286 μs |  1.79 |    2.15 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  8.549 μs | 147.826 μs |  8.103 μs | 4.299 μs |  1.83 |    1.96 |    1 |     120 B |        1.07 |
