```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **10.807 μs** | **211.544 μs** | **11.595 μs** | **4.248 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 12.166 μs | 242.205 μs | 13.276 μs | 4.839 μs |  2.14 |    2.61 |    3 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 11.681 μs | 223.874 μs | 12.271 μs | 5.129 μs |  2.06 |    2.44 |    3 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  9.007 μs | 174.363 μs |  9.557 μs | 3.797 μs |  1.59 |    1.89 |    1 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  9.027 μs | 168.556 μs |  9.239 μs | 4.499 μs |  1.59 |    1.85 |    1 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **9.217 μs** | **142.625 μs** |  **7.818 μs** | **5.079 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.728 μs | 140.529 μs |  7.703 μs | 3.406 μs |  1.24 |    1.34 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 11.148 μs | 151.140 μs |  8.285 μs | 6.973 μs |  1.79 |    1.56 |    3 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  8.536 μs | 164.476 μs |  9.015 μs | 3.747 μs |  1.37 |    1.55 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 11.635 μs | 207.033 μs | 11.348 μs | 5.570 μs |  1.87 |    1.98 |    4 |      64 B |        1.14 |
