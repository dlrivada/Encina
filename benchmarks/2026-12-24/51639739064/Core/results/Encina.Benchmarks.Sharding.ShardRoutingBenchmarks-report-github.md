```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **11.418 μs** | **270.284 μs** | **14.815 μs** | **3.096 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.903 μs | 147.930 μs |  8.109 μs | 2.505 μs |  1.70 |    2.31 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.187 μs | 162.067 μs |  8.883 μs | 2.204 μs |  1.77 |    2.50 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  8.262 μs | 153.288 μs |  8.402 μs | 3.516 μs |  2.03 |    2.48 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.869 μs | 152.981 μs |  8.385 μs | 5.280 μs |  2.43 |    2.62 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  7.765 μs | 159.143 μs |  8.723 μs | 2.986 μs |  1.91 |    2.51 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  7.811 μs | 147.169 μs |  8.067 μs | 3.396 μs |  1.92 |    2.37 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 13.261 μs | 260.155 μs | 14.260 μs | 5.270 μs |  3.26 |    4.15 |    5 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.604 μs** | **133.656 μs** |  **7.326 μs** | **3.586 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.936 μs | 161.262 μs |  8.839 μs | 1.964 μs |  1.52 |    2.05 |    2 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.686 μs | 126.993 μs |  6.961 μs | 2.956 μs |  1.46 |    1.68 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.811 μs | 135.641 μs |  7.435 μs | 3.787 μs |  1.71 |    1.83 |    3 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.521 μs | 130.448 μs |  7.150 μs | 7.764 μs |  2.52 |    2.05 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.477 μs | 134.875 μs |  7.393 μs | 3.426 μs |  1.64 |    1.81 |    3 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.943 μs | 180.711 μs |  9.905 μs | 3.456 μs |  1.96 |    2.36 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.448 μs | 140.755 μs |  7.715 μs | 5.390 μs |  2.07 |    1.99 |    4 |     200 B |        1.79 |
