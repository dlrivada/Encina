```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.25 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.821 μs** | **163.271 μs** |  **8.949 μs** | **2.775 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  7.851 μs | 156.237 μs |  8.564 μs | 3.226 μs |  2.12 |    2.63 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  9.006 μs | 161.040 μs |  8.827 μs | 4.127 μs |  2.43 |    2.78 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.118 μs | 171.015 μs |  9.374 μs | 3.056 μs |  2.19 |    2.84 |    1 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 10.596 μs | 240.212 μs | 13.167 μs | 3.246 μs |  2.86 |    3.93 |    3 |      64 B |        1.14 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **8.763 μs** | **159.805 μs** |  **8.759 μs** | **4.148 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  7.494 μs | 128.617 μs |  7.050 μs | 3.687 μs |  1.50 |    1.62 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  9.788 μs | 158.657 μs |  8.697 μs | 4.989 μs |  1.96 |    2.04 |    4 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.728 μs | 157.617 μs |  8.640 μs | 2.845 μs |  1.54 |    1.91 |    2 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  7.645 μs | 130.802 μs |  7.170 μs | 3.717 μs |  1.53 |    1.65 |    1 |      64 B |        1.14 |
