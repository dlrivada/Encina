```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.47 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **9.217 μs** | **198.510 μs** | **10.881 μs** | **3.046 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.639 μs | 158.698 μs |  8.699 μs | 1.784 μs |  1.61 |    2.33 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.247 μs | 154.780 μs |  8.484 μs | 2.515 μs |  1.76 |    2.32 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.010 μs | 168.540 μs |  9.238 μs | 4.258 μs |  2.19 |    2.61 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.955 μs | 153.492 μs |  8.413 μs | 5.320 μs |  2.42 |    2.52 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 10.439 μs | 238.768 μs | 13.088 μs | 3.175 μs |  2.53 |    3.53 |    6 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  7.945 μs | 155.974 μs |  8.549 μs | 3.246 μs |  1.93 |    2.38 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 11.475 μs | 213.144 μs | 11.683 μs | 5.150 μs |  2.79 |    3.30 |    7 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.494 μs** | **128.603 μs** |  **7.049 μs** | **3.656 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.068 μs | 126.871 μs |  6.954 μs | 2.184 μs |  1.32 |    1.62 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  7.794 μs | 167.166 μs |  9.163 μs | 2.614 μs |  1.69 |    2.13 |    3 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.731 μs | 132.610 μs |  7.269 μs | 3.778 μs |  1.68 |    1.77 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 12.203 μs | 184.231 μs | 10.098 μs | 6.763 μs |  2.65 |    2.55 |    6 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.163 μs | 128.239 μs |  7.029 μs | 3.215 μs |  1.55 |    1.69 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  7.852 μs | 136.067 μs |  7.458 μs | 3.958 μs |  1.70 |    1.81 |    4 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  8.970 μs | 130.307 μs |  7.143 μs | 5.110 μs |  1.94 |    1.83 |    5 |     200 B |        1.79 |
