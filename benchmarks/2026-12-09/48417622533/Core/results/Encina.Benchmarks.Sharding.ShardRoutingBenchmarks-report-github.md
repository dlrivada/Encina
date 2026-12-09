```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **6.726 μs** | **142.373 μs** |  **7.804 μs** | **2.706 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 7.359 μs | 187.950 μs | 10.302 μs | 1.627 μs |  2.46 |    3.88 |    3 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 5.752 μs | 132.145 μs |  7.243 μs | 1.852 μs |  1.93 |    2.78 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 9.399 μs | 192.959 μs | 10.577 μs | 3.798 μs |  3.15 |    4.17 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 8.993 μs | 155.126 μs |  8.503 μs | 4.541 μs |  3.01 |    3.52 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 9.841 μs | 136.514 μs |  7.483 μs | 8.951 μs |  3.29 |    3.36 |    4 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 8.043 μs | 159.352 μs |  8.735 μs | 4.066 μs |  2.69 |    3.47 |    4 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 9.651 μs | 173.386 μs |  9.504 μs | 5.639 μs |  3.23 |    3.89 |    4 |     200 B |        1.79 |
|                                  |            |          |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **7.258 μs** | **122.949 μs** |  **6.739 μs** | **3.978 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 7.461 μs |  92.587 μs |  5.075 μs | 9.760 μs |  1.68 |    1.48 |    3 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 5.333 μs |  95.846 μs |  5.254 μs | 2.766 μs |  1.20 |    1.35 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 8.645 μs | 152.595 μs |  8.364 μs | 4.719 μs |  1.95 |    2.16 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 9.741 μs | 114.655 μs |  6.285 μs | 6.190 μs |  2.20 |    1.87 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 6.725 μs | 109.923 μs |  6.025 μs | 3.820 μs |  1.52 |    1.59 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 7.626 μs | 103.228 μs |  5.658 μs | 5.406 μs |  1.72 |    1.59 |    4 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 9.748 μs | 111.783 μs |  6.127 μs | 7.079 μs |  2.20 |    1.84 |    5 |     200 B |        1.79 |
