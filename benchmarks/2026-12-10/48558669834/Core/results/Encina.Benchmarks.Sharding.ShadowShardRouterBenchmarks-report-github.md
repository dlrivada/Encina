```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          |  **8.853 μs** | **178.666 μs** |  **9.793 μs** | **3.687 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          |  8.195 μs | 167.335 μs |  9.172 μs | 3.035 μs |  1.88 |    2.40 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          |  8.970 μs | 158.467 μs |  8.686 μs | 4.228 μs |  2.06 |    2.36 |    1 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          |  7.968 μs | 154.711 μs |  8.480 μs | 3.407 μs |  1.83 |    2.25 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          |  8.252 μs | 162.358 μs |  8.899 μs | 3.336 μs |  1.89 |    2.35 |    1 |     120 B |        1.07 |
|                                          |            |           |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         |  **7.701 μs** | **138.071 μs** |  **7.568 μs** | **3.697 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         |  9.664 μs | 185.323 μs | 10.158 μs | 4.087 μs |  2.15 |    2.52 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 10.246 μs | 148.604 μs |  8.145 μs | 6.452 μs |  2.28 |    2.19 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         |  7.644 μs | 150.710 μs |  8.261 μs | 3.025 μs |  1.70 |    2.04 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         |  9.568 μs | 176.729 μs |  9.687 μs | 4.258 μs |  2.13 |    2.42 |    1 |     120 B |        1.07 |
