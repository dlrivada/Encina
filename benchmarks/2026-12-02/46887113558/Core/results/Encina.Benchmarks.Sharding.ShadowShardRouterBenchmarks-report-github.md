```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.77GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **10.132 μs** | **230.119 μs** | **12.614 μs** | **3.335 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.459 μs | 176.253 μs |  9.661 μs | 3.405 μs |  2.15 |    2.88 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 10.869 μs | 213.816 μs | 11.720 μs | 4.857 μs |  2.76 |    3.55 |    1 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  9.043 μs | 176.827 μs |  9.692 μs | 3.746 μs |  2.30 |    2.94 |    1 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 10.406 μs | 231.383 μs | 12.683 μs | 3.365 μs |  2.64 |    3.73 |    1 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.885 μs** | **133.602 μs** |  **7.323 μs** | **4.126 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  9.184 μs | 170.640 μs |  9.353 μs | 4.266 μs |  1.88 |    2.13 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.227 μs | 143.501 μs |  7.866 μs | 4.888 μs |  1.89 |    1.88 |    1 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  9.364 μs | 190.088 μs | 10.419 μs | 3.616 μs |  1.92 |    2.33 |    2 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  8.336 μs | 155.827 μs |  8.541 μs | 3.566 μs |  1.71 |    1.95 |    1 |      64 B |        1.14 |
