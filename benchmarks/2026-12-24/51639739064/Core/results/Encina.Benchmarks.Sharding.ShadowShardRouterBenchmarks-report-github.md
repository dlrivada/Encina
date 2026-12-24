```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **17.458 μs** | **473.012 μs** | **25.927 μs** | **2.860 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.775 μs | 187.224 μs | 10.262 μs | 3.615 μs |  2.46 |    3.50 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 12.936 μs | 286.844 μs | 15.723 μs | 4.929 μs |  3.63 |    5.31 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.366 μs | 180.892 μs |  9.915 μs | 3.154 μs |  2.35 |    3.37 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  9.253 μs | 199.007 μs | 10.908 μs | 4.083 μs |  2.60 |    3.71 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.784 μs** | **120.712 μs** |  **6.617 μs** | **4.158 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  8.083 μs | 120.710 μs |  6.617 μs | 4.499 μs |  1.54 |    1.43 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.642 μs | 119.596 μs |  6.555 μs | 7.299 μs |  1.83 |    1.50 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  9.037 μs | 164.037 μs |  8.991 μs | 4.529 μs |  1.72 |    1.85 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  9.052 μs | 116.297 μs |  6.375 μs | 6.165 μs |  1.72 |    1.44 |    2 |     120 B |        1.07 |
