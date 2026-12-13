```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                           | ShardCount | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|---------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **6.280 μs** | **4.214 μs** | **6.307 μs** | **2.088 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 5.584 μs | 4.281 μs | 6.408 μs | 1.227 μs |  2.07 |    2.99 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 5.674 μs | 4.052 μs | 6.065 μs | 1.437 μs |  2.10 |    2.86 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 6.875 μs | 4.717 μs | 7.060 μs | 2.293 μs |  2.55 |    3.36 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 7.787 μs | 4.276 μs | 6.400 μs | 3.745 μs |  2.88 |    3.22 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 6.618 μs | 4.755 μs | 7.116 μs | 1.888 μs |  2.45 |    3.36 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 6.771 μs | 4.769 μs | 7.139 μs | 2.008 μs |  2.51 |    3.38 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 8.056 μs | 4.665 μs | 6.983 μs | 3.541 μs |  2.98 |    3.46 |    3 |     200 B |        1.79 |
|                                  |            |          |          |          |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **5.633 μs** | **3.138 μs** | **4.696 μs** | **2.369 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 4.977 μs | 3.510 μs | 5.254 μs | 1.522 μs |  1.56 |    2.02 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 5.341 μs | 3.435 μs | 5.142 μs | 1.983 μs |  1.67 |    2.01 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 6.421 μs | 3.871 μs | 5.794 μs | 2.604 μs |  2.01 |    2.30 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 8.957 μs | 3.400 μs | 5.089 μs | 5.569 μs |  2.80 |    2.34 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 5.697 μs | 3.781 μs | 5.542 μs | 2.173 μs |  1.78 |    2.16 |    3 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 6.184 μs | 3.546 μs | 5.307 μs | 2.724 μs |  1.93 |    2.13 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 7.336 μs | 3.695 μs | 5.531 μs | 3.731 μs |  2.29 |    2.30 |    4 |     200 B |        1.79 |
