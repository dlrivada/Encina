```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.627 μs** | **166.314 μs** |  **9.116 μs** | **1.8930 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.237 μs | 139.166 μs |  7.628 μs | 1.0810 μs |  3.08 |    5.54 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  4.881 μs | 128.795 μs |  7.060 μs | 0.9920 μs |  2.87 |    5.13 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  7.114 μs | 185.946 μs | 10.192 μs | 1.5220 μs |  4.18 |    7.42 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  7.739 μs | 147.748 μs |  8.099 μs | 3.6560 μs |  4.54 |    6.43 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  8.840 μs | 237.247 μs | 13.004 μs | 1.8130 μs |  5.19 |    9.42 |    4 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  6.126 μs | 151.508 μs |  8.305 μs | 1.7420 μs |  3.60 |    6.13 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  6.780 μs | 161.248 μs |  8.839 μs | 2.3840 μs |  3.98 |    6.58 |    2 |     200 B |        1.79 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **5.682 μs** | **124.868 μs** |  **6.844 μs** | **2.3940 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  4.637 μs | 103.292 μs |  5.662 μs | 1.6530 μs |  2.16 |    3.30 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.173 μs | 131.808 μs |  7.225 μs | 2.4140 μs |  2.88 |    4.26 |    4 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 10.649 μs | 257.103 μs | 14.093 μs | 3.6550 μs |  4.97 |    8.05 |    7 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  7.979 μs | 122.036 μs |  6.689 μs | 4.8080 μs |  3.72 |    4.43 |    6 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  5.531 μs | 117.974 μs |  6.467 μs | 2.5640 μs |  2.58 |    3.81 |    3 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  4.817 μs | 119.465 μs |  6.548 μs | 1.3720 μs |  2.25 |    3.72 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  6.256 μs | 113.586 μs |  6.226 μs | 3.1950 μs |  2.92 |    3.86 |    5 |     200 B |        1.79 |
