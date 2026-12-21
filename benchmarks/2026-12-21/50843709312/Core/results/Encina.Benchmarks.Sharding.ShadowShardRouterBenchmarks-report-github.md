```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.46GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.36 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **5.705 μs** | **150.431 μs** | **8.246 μs** | **1.172 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 5.074 μs | 127.677 μs | 6.998 μs | 1.292 μs |  3.90 |    6.41 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 5.732 μs | 134.519 μs | 7.373 μs | 1.733 μs |  4.41 |    6.85 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 6.266 μs | 170.519 μs | 9.347 μs | 1.092 μs |  4.82 |    8.43 |    3 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 5.044 μs | 128.761 μs | 7.058 μs | 1.192 μs |  3.88 |    6.44 |    1 |     120 B |        1.07 |
|                                          |            |          |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **4.300 μs** |  **92.081 μs** | **5.047 μs** | **1.542 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 4.857 μs | 106.418 μs | 5.833 μs | 1.893 μs |  2.52 |    3.43 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 5.352 μs | 101.836 μs | 5.582 μs | 2.674 μs |  2.78 |    3.39 |    1 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 4.684 μs | 106.935 μs | 5.861 μs | 1.533 μs |  2.43 |    3.41 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 5.121 μs | 109.214 μs | 5.986 μs | 2.073 μs |  2.66 |    3.54 |    1 |     120 B |        1.07 |
