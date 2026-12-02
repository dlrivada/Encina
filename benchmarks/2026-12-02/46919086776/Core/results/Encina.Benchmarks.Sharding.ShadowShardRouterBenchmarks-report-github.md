```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **10.649 μs** | **228.962 μs** | **12.550 μs** | **3.956 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.730 μs | 179.094 μs |  9.817 μs | 3.575 μs |  1.87 |    2.44 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.992 μs | 195.090 μs | 10.694 μs | 4.367 μs |  2.14 |    2.69 |    1 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  9.491 μs | 200.581 μs | 10.995 μs | 3.385 μs |  2.03 |    2.71 |    1 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.696 μs | 182.356 μs |  9.996 μs | 3.496 μs |  1.86 |    2.47 |    1 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **8.246 μs** | **126.855 μs** |  **6.953 μs** | **4.297 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 10.125 μs | 188.302 μs | 10.321 μs | 4.226 μs |  1.80 |    1.97 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 10.019 μs | 150.994 μs |  8.276 μs | 5.549 μs |  1.78 |    1.66 |    1 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  8.743 μs | 154.955 μs |  8.494 μs | 4.047 μs |  1.56 |    1.63 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  9.404 μs | 150.969 μs |  8.275 μs | 5.508 μs |  1.67 |    1.63 |    1 |      64 B |        1.14 |
