```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **7.221 μs** | **148.375 μs** |  **8.133 μs** | **3.256 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  7.202 μs | 143.278 μs |  7.854 μs | 2.917 μs |  2.19 |    2.90 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  7.721 μs | 154.367 μs |  8.461 μs | 3.432 μs |  2.35 |    3.12 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  8.116 μs | 206.848 μs | 11.338 μs | 2.207 μs |  2.47 |    3.96 |    3 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  7.136 μs | 180.075 μs |  9.871 μs | 1.529 μs |  2.17 |    3.45 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **9.403 μs** | **127.039 μs** |  **6.963 μs** | **7.540 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  6.157 μs |  99.207 μs |  5.438 μs | 3.380 μs |  0.97 |    1.05 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         |  8.383 μs | 106.473 μs |  5.836 μs | 5.913 μs |  1.32 |    1.24 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  6.811 μs | 105.952 μs |  5.808 μs | 3.835 μs |  1.07 |    1.14 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 10.574 μs | 191.312 μs | 10.486 μs | 5.182 μs |  1.66 |    1.96 |    3 |     120 B |        1.07 |
