```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.32 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **12.269 μs** | **306.828 μs** | **16.818 μs** | **3.027 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  8.298 μs | 206.308 μs | 11.308 μs | 2.139 μs |  2.32 |    3.67 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.428 μs | 171.858 μs |  9.420 μs | 2.464 μs |  2.08 |    3.10 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 13.862 μs | 332.668 μs | 18.235 μs | 4.073 μs |  3.87 |    5.95 |    5 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.498 μs | 172.591 μs |  9.460 μs | 5.209 μs |  2.93 |    3.43 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  8.315 μs | 171.158 μs |  9.382 μs | 3.880 μs |  2.32 |    3.18 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  8.760 μs | 172.446 μs |  9.452 μs | 4.256 μs |  2.45 |    3.24 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 10.473 μs | 194.922 μs | 10.684 μs | 5.121 μs |  2.93 |    3.72 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **15.083 μs** | **349.507 μs** | **19.158 μs** | **4.720 μs** |  **1.00** |    **0.00** |    **7** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.029 μs | 115.785 μs |  6.347 μs | 3.011 μs |  1.08 |    1.37 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 11.421 μs | 270.222 μs | 14.812 μs | 3.139 μs |  2.05 |    3.05 |    3 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  8.723 μs | 122.425 μs |  6.711 μs | 5.705 μs |  1.57 |    1.62 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 15.071 μs | 227.860 μs | 12.490 μs | 8.751 μs |  2.70 |    2.93 |    6 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 12.596 μs | 276.183 μs | 15.139 μs | 4.779 μs |  2.26 |    3.17 |    5 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.436 μs | 117.211 μs |  6.425 μs | 5.562 μs |  1.51 |    1.56 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 12.430 μs | 202.277 μs | 11.087 μs | 7.407 μs |  2.23 |    2.53 |    4 |     200 B |        1.79 |
