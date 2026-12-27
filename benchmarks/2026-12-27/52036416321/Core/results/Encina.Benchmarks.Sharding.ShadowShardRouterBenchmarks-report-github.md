```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.44 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                   | ShardCount | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **7.639 μs** | **4.9566 μs** | **7.4187 μs** | **2.690 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 7.439 μs | 4.5223 μs | 6.7688 μs | 2.946 μs |  2.00 |    2.34 |    3 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 6.415 μs | 4.2605 μs | 5.9726 μs | 3.627 μs |  1.73 |    2.05 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 2.630 μs | 0.0990 μs | 0.1356 μs | 2.604 μs |  0.71 |    0.40 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 7.900 μs | 5.0666 μs | 7.5834 μs | 2.865 μs |  2.13 |    2.59 |    3 |     120 B |        1.07 |
|                                          |            |          |           |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **7.474 μs** | **4.3035 μs** | **6.4412 μs** | **3.166 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 8.151 μs | 4.9830 μs | 7.4583 μs | 3.296 μs |  1.94 |    2.22 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 9.219 μs | 4.8017 μs | 7.1869 μs | 4.468 μs |  2.19 |    2.22 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 7.321 μs | 4.2879 μs | 6.4179 μs | 3.066 μs |  1.74 |    1.92 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 8.003 μs | 4.5273 μs | 6.7763 μs | 3.392 μs |  1.90 |    2.05 |    1 |     120 B |        1.07 |
