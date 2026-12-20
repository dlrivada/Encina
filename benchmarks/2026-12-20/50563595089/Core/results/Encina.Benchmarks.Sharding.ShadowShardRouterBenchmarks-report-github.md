```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                                   | ShardCount | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|---------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **2.342 μs** | **1.870 μs** | **2.559 μs** | **1.538 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 4.330 μs | 3.402 μs | 5.092 μs | 1.179 μs |  3.15 |    4.58 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 5.277 μs | 3.277 μs | 4.803 μs | 2.828 μs |  3.84 |    4.53 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 4.002 μs | 3.029 μs | 4.440 μs | 1.386 μs |  2.92 |    4.03 |    1 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 4.374 μs | 2.899 μs | 4.249 μs | 2.333 μs |  3.19 |    3.95 |    2 |     120 B |        1.07 |
|                                          |            |          |          |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **5.899 μs** | **3.083 μs** | **4.614 μs** | **2.804 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 5.089 μs | 2.488 μs | 3.647 μs | 2.861 μs |  1.38 |    1.32 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 8.213 μs | 4.000 μs | 5.864 μs | 4.362 μs |  2.23 |    2.12 |    3 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 5.178 μs | 2.360 μs | 3.533 μs | 3.168 μs |  1.41 |    1.30 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 5.890 μs | 2.456 μs | 3.676 μs | 3.625 μs |  1.60 |    1.39 |    1 |     120 B |        1.07 |
