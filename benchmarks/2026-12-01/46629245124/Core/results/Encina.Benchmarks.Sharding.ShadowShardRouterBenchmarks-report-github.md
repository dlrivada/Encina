```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.841 μs** | **158.872 μs** |  **8.708 μs** | **3.056 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 10.560 μs | 222.564 μs | 12.199 μs | 3.998 μs |  2.72 |    3.51 |    3 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.849 μs | 158.047 μs |  8.663 μs | 5.471 μs |  2.53 |    2.68 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.259 μs | 163.813 μs |  8.979 μs | 3.246 μs |  2.12 |    2.62 |    1 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  9.170 μs | 162.466 μs |  8.905 μs | 4.368 μs |  2.36 |    2.67 |    2 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **8.479 μs** | **135.128 μs** |  **7.407 μs** | **4.208 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  9.604 μs | 171.941 μs |  9.425 μs | 4.729 μs |  1.71 |    1.83 |    2 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.959 μs | 152.552 μs |  8.362 μs | 5.771 μs |  1.77 |    1.68 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  8.226 μs | 156.097 μs |  8.556 μs | 3.437 μs |  1.47 |    1.64 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 11.839 μs | 214.459 μs | 11.755 μs | 5.620 μs |  2.11 |    2.27 |    2 |      64 B |        1.14 |
