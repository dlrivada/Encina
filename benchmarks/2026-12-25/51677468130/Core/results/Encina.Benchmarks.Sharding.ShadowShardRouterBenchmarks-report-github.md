```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                   | ShardCount | Mean      | Error    | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|---------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **8.762 μs** | **5.794 μs** | **8.492 μs** | **3.335 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.396 μs | 4.977 μs | 7.449 μs | 3.780 μs |  1.94 |    2.27 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.615 μs | 5.093 μs | 7.624 μs | 5.411 μs |  2.22 |    2.39 |    1 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.703 μs | 5.950 μs | 8.905 μs | 2.828 μs |  2.01 |    2.62 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.545 μs | 4.808 μs | 7.197 μs | 6.944 μs |  1.97 |    2.22 |    1 |     120 B |        1.07 |
|                                          |            |           |          |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **8.631 μs** | **4.580 μs** | **6.854 μs** | **4.290 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  8.245 μs | 4.366 μs | 6.535 μs | 4.044 μs |  1.54 |    1.57 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 11.422 μs | 4.613 μs | 6.904 μs | 8.530 μs |  2.14 |    1.80 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  8.042 μs | 4.137 μs | 6.191 μs | 4.141 μs |  1.51 |    1.50 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  8.549 μs | 4.779 μs | 7.153 μs | 4.306 μs |  1.60 |    1.69 |    1 |     120 B |        1.07 |
