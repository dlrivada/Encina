```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **6.586 μs** | **176.511 μs** |  **9.675 μs** | **1.181 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 5.659 μs | 142.105 μs |  7.789 μs | 1.703 μs |  4.00 |    6.47 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 6.306 μs | 147.329 μs |  8.076 μs | 2.143 μs |  4.46 |    6.81 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 6.937 μs | 184.636 μs | 10.121 μs | 1.623 μs |  4.90 |    8.31 |    4 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 5.401 μs | 127.081 μs |  6.966 μs | 2.043 μs |  3.82 |    5.87 |    1 |      64 B |        1.14 |
|                                          |            |          |            |           |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **5.134 μs** | **105.204 μs** |  **5.767 μs** | **2.413 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 6.129 μs | 144.847 μs |  7.940 μs | 1.993 μs |  2.68 |    4.12 |    2 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 4.671 μs |  85.686 μs |  4.697 μs | 2.234 μs |  2.04 |    2.61 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 4.370 μs | 102.140 μs |  5.599 μs | 1.573 μs |  1.91 |    2.91 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 4.940 μs | 105.224 μs |  5.768 μs | 2.203 μs |  2.16 |    3.06 |    2 |      64 B |        1.14 |
