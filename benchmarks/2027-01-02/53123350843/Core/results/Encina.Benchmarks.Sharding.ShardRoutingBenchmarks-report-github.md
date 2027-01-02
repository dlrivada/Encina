```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.915 μs** | **157.831 μs** |  **8.651 μs** | **3.016 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.843 μs | 152.597 μs |  8.364 μs | 2.084 μs |  1.69 |    2.27 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.340 μs | 157.422 μs |  8.629 μs | 2.535 μs |  1.81 |    2.36 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.277 μs | 164.553 μs |  9.020 μs | 4.578 μs |  2.29 |    2.57 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.898 μs | 155.368 μs |  8.516 μs | 5.460 μs |  2.45 |    2.52 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 10.817 μs | 246.211 μs | 13.496 μs | 3.186 μs |  2.67 |    3.64 |    5 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  8.964 μs | 187.058 μs | 10.253 μs | 3.317 μs |  2.22 |    2.82 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  9.744 μs | 156.052 μs |  8.554 μs | 5.089 μs |  2.41 |    2.51 |    4 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.618 μs** | **133.513 μs** |  **7.318 μs** | **3.717 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.342 μs | 129.014 μs |  7.072 μs | 2.324 μs |  1.39 |    1.69 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.772 μs | 133.292 μs |  7.306 μs | 2.655 μs |  1.48 |    1.76 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  8.189 μs | 142.825 μs |  7.829 μs | 3.968 μs |  1.79 |    1.94 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.866 μs | 145.895 μs |  7.997 μs | 7.294 μs |  2.60 |    2.22 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.323 μs | 133.972 μs |  7.343 μs | 3.306 μs |  1.60 |    1.80 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  7.818 μs | 129.123 μs |  7.078 μs | 3.817 μs |  1.71 |    1.78 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.027 μs | 133.053 μs |  7.293 μs | 5.069 μs |  1.98 |    1.89 |    3 |     200 B |        1.79 |
