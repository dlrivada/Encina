```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                                   | ShardCount | Mean     | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|----------------------------------------- |----------- |---------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Bare HashRouter&#39;**                        | **3**          | **7.458 μs** | **168.728 μs** | **9.249 μs** | **2.523 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 3          | 7.044 μs | 155.698 μs | 8.534 μs | 2.714 μs |  2.42 |    3.42 |    1 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 3          | 8.072 μs | 146.497 μs | 8.030 μs | 3.786 μs |  2.78 |    3.39 |    2 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 3          | 7.522 μs | 150.295 μs | 8.238 μs | 3.285 μs |  2.59 |    3.38 |    2 |     104 B |        0.93 |
| &#39;Decorated GetShardConnectionString&#39;     | 3          | 7.341 μs | 152.008 μs | 8.332 μs | 3.025 μs |  2.53 |    3.39 |    1 |     120 B |        1.07 |
|                                          |            |          |            |          |          |       |         |      |           |             |
| **&#39;Bare HashRouter&#39;**                        | **50**         | **7.508 μs** | **158.914 μs** | **8.711 μs** | **2.875 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Decorated GetShardId (production path)&#39; | 50         | 8.009 μs | 163.275 μs | 8.950 μs | 3.145 μs |  2.36 |    3.05 |    2 |     112 B |        1.00 |
| &#39;Decorated CompareAsync&#39;                 | 50         | 7.472 μs | 111.825 μs | 6.130 μs | 4.217 μs |  2.20 |    2.29 |    1 |     312 B |        2.79 |
| &#39;Decorated GetAllShardIds&#39;               | 50         | 6.530 μs | 117.271 μs | 6.428 μs | 2.945 μs |  1.92 |    2.26 |    1 |     480 B |        4.29 |
| &#39;Decorated GetShardConnectionString&#39;     | 50         | 7.174 μs | 126.259 μs | 6.921 μs | 3.345 μs |  2.11 |    2.45 |    1 |     120 B |        1.07 |
