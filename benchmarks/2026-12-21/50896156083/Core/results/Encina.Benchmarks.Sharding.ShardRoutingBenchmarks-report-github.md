```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.73 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.920 μs** | **174.200 μs** |  **9.548 μs** | **2.789 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  8.473 μs | 211.263 μs | 11.580 μs | 2.529 μs |  2.55 |    3.90 |    2 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.876 μs | 177.714 μs |  9.741 μs | 2.669 μs |  2.37 |    3.35 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.279 μs | 199.614 μs | 10.942 μs | 3.741 μs |  2.79 |    3.80 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 13.548 μs | 265.476 μs | 14.552 μs | 5.943 μs |  4.08 |    5.17 |    6 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  8.033 μs | 170.904 μs |  9.368 μs | 3.256 μs |  2.42 |    3.26 |    1 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 13.214 μs | 335.338 μs | 18.381 μs | 3.062 μs |  3.98 |    6.18 |    5 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 10.632 μs | 203.008 μs | 11.128 μs | 4.982 μs |  3.20 |    3.98 |    4 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.812 μs** | **122.952 μs** |  **6.739 μs** | **4.820 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.053 μs | 117.365 μs |  6.433 μs | 2.925 μs |  1.20 |    1.43 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.399 μs | 112.904 μs |  6.189 μs | 3.206 μs |  1.27 |    1.41 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  8.097 μs | 124.241 μs |  6.810 μs | 5.097 μs |  1.61 |    1.61 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.517 μs | 134.375 μs |  7.366 μs | 7.946 μs |  2.29 |    1.94 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.818 μs | 117.392 μs |  6.435 μs | 5.385 μs |  1.55 |    1.53 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.047 μs | 123.960 μs |  6.795 μs | 5.045 μs |  1.60 |    1.61 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 10.136 μs | 129.498 μs |  7.098 μs | 6.840 μs |  2.01 |    1.79 |    3 |     200 B |        1.79 |
