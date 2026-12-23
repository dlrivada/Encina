```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.84GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **7.958 μs** | **166.474 μs** | **9.125 μs** | **2.695 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 8.219 μs | 167.110 μs | 9.160 μs | 3.026 μs |  2.18 |    2.75 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 8.940 μs | 152.151 μs | 8.340 μs | 4.398 μs |  2.38 |    2.62 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 7.764 μs | 153.722 μs | 8.426 μs | 3.066 μs |  2.06 |    2.55 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 7.867 μs | 154.485 μs | 8.468 μs | 3.195 μs |  2.09 |    2.56 |    1 |     120 B |        1.07 |
|                                          |            |          |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **7.517 μs** | **133.092 μs** | **7.295 μs** | **3.426 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 7.527 μs | 133.898 μs | 7.339 μs | 3.456 μs |  1.68 |    1.83 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 8.984 μs | 142.709 μs | 7.822 μs | 4.639 μs |  2.00 |    2.01 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 7.327 μs | 133.734 μs | 7.330 μs | 3.246 μs |  1.63 |    1.82 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 7.775 μs | 133.911 μs | 7.340 μs | 3.597 μs |  1.73 |    1.85 |    1 |     120 B |        1.07 |
