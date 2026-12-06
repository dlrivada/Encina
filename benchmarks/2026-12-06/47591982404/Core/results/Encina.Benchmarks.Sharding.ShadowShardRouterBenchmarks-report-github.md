```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                   | ShardCount | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|---------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **8.250 μs** | **5.556 μs** | **8.316 μs** | **2.691 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 8.440 μs | 5.673 μs | 8.492 μs | 2.890 μs |  2.24 |    2.85 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 9.034 μs | 5.256 μs | 7.867 μs | 3.792 μs |  2.40 |    2.73 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 6.080 μs | 5.509 μs | 7.723 μs | 2.796 μs |  1.61 |    2.49 |    1 |     104 B |        1.86 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 8.173 μs | 5.374 μs | 8.043 μs | 2.731 μs |  2.17 |    2.72 |    1 |      64 B |        1.14 |
|                                          |            |          |          |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **8.683 μs** | **5.474 μs** | **8.194 μs** | **3.241 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 7.749 μs | 4.445 μs | 6.652 μs | 3.317 μs |  1.78 |    1.99 |    1 |      56 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 8.465 μs | 4.238 μs | 6.212 μs | 4.569 μs |  1.95 |    1.94 |    2 |     312 B |        5.57 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 7.092 μs | 3.908 μs | 5.849 μs | 3.075 μs |  1.63 |    1.77 |    1 |     480 B |        8.57 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 7.586 μs | 4.130 μs | 6.182 μs | 3.407 μs |  1.74 |    1.88 |    1 |      64 B |        1.14 |
