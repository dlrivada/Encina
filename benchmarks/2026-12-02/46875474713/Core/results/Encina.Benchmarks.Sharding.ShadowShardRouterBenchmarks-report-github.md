```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **9.026 μs** | **220.854 μs** | **12.106 μs** | **2.173 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  6.991 μs | 152.969 μs |  8.385 μs | 2.484 μs |  2.40 |    3.33 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 13.977 μs | 345.569 μs | 18.942 μs | 3.505 μs |  4.80 |    7.35 |    3 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  7.445 μs | 150.773 μs |  8.264 μs | 2.865 μs |  2.55 |    3.35 |    1 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  7.328 μs | 153.682 μs |  8.424 μs | 2.824 μs |  2.51 |    3.38 |    1 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **6.413 μs** | **111.964 μs** |  **6.137 μs** | **3.335 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  6.376 μs | 114.690 μs |  6.287 μs | 2.984 μs |  1.67 |    1.88 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  7.311 μs | 108.466 μs |  5.945 μs | 4.276 μs |  1.92 |    1.88 |    1 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  6.132 μs | 108.280 μs |  5.935 μs | 2.964 μs |  1.61 |    1.78 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  6.897 μs | 111.234 μs |  6.097 μs | 3.795 μs |  1.81 |    1.88 |    1 |      64 B |        1.14 |
