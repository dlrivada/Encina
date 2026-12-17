```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.36GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median     | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|-----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **5.202 μs** | **127.843 μs** |  **7.007 μs** |  **1.5630 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  4.524 μs | 124.917 μs |  6.847 μs |  0.6810 μs |  3.06 |    5.56 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  6.897 μs | 190.863 μs | 10.462 μs |  1.2720 μs |  4.66 |    8.49 |    4 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  6.209 μs | 150.857 μs |  8.269 μs |  1.8930 μs |  4.20 |    6.90 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  7.852 μs | 178.058 μs |  9.760 μs |  2.4230 μs |  5.31 |    8.28 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  5.058 μs | 127.271 μs |  6.976 μs |  1.5730 μs |  3.42 |    5.78 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  5.622 μs | 145.398 μs |  7.970 μs |  1.2020 μs |  3.80 |    6.56 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  7.905 μs | 193.347 μs | 10.598 μs |  2.6940 μs |  5.34 |    8.83 |    5 |     200 B |        1.79 |
|                                  |            |           |            |           |            |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **4.901 μs** | **116.950 μs** |  **6.410 μs** |  **1.4320 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 11.404 μs | 191.253 μs | 10.483 μs | 11.9880 μs |  6.87 |    8.08 |    3 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  4.093 μs |  97.596 μs |  5.350 μs |  1.3820 μs |  2.47 |    3.74 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  4.767 μs | 101.603 μs |  5.569 μs |  2.0130 μs |  2.87 |    4.00 |    1 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  7.314 μs | 116.759 μs |  6.400 μs |  3.9960 μs |  4.41 |    5.02 |    2 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  4.414 μs | 103.338 μs |  5.664 μs |  1.4130 μs |  2.66 |    3.98 |    1 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  5.655 μs | 136.790 μs |  7.498 μs |  1.7130 μs |  3.41 |    5.23 |    1 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  5.658 μs | 117.712 μs |  6.452 μs |  2.6940 μs |  3.41 |    4.66 |    1 |     200 B |        1.79 |
