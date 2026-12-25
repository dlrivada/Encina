```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.7 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.913 μs** | **171.083 μs** |  **9.378 μs** |  **2.722 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  9.055 μs | 139.499 μs |  7.646 μs |  8.099 μs |  2.59 |    2.72 |    3 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.899 μs | 140.079 μs |  7.678 μs |  6.452 μs |  2.84 |    2.82 |    4 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 10.623 μs | 175.153 μs |  9.601 μs |  7.810 μs |  3.04 |    3.34 |    5 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.868 μs | 223.883 μs | 12.272 μs |  2.139 μs |  2.54 |    3.86 |    2 |     120 B |        1.07 |
|                                          |            |           |            |           |           |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **5.974 μs** |  **85.560 μs** |  **4.690 μs** |  **3.697 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.417 μs | 128.366 μs |  7.036 μs |  3.887 μs |  1.75 |    1.81 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 21.300 μs | 301.604 μs | 16.532 μs | 22.448 μs |  5.03 |    4.48 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.544 μs | 105.324 μs |  5.773 μs |  5.298 μs |  1.78 |    1.57 |    2 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  7.359 μs | 109.021 μs |  5.976 μs |  4.814 μs |  1.74 |    1.60 |    2 |     120 B |        1.07 |
