```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.3 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.087 μs** | **151.175 μs** |  **8.286 μs** | **2.373 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.692 μs | 126.878 μs |  6.955 μs | 1.813 μs |  1.76 |    2.40 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  6.744 μs | 143.859 μs |  7.885 μs | 2.454 μs |  2.09 |    2.75 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  8.029 μs | 162.418 μs |  8.903 μs | 3.045 μs |  2.49 |    3.14 |    3 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  8.943 μs | 144.901 μs |  7.942 μs | 4.998 μs |  2.77 |    2.97 |    4 |     416 B |        7.43 |
| GetAllShardIds                   | 3          |  7.688 μs | 174.456 μs |  9.563 μs | 2.343 μs |  2.38 |    3.29 |    2 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  6.873 μs | 136.067 μs |  7.458 μs | 2.974 μs |  2.13 |    2.64 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          | 10.215 μs | 191.646 μs | 10.505 μs | 4.336 μs |  3.16 |    3.77 |    4 |     152 B |        2.71 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **6.750 μs** | **120.095 μs** |  **6.583 μs** | **3.295 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  4.881 μs | 113.879 μs |  6.242 μs | 1.342 μs |  1.23 |    1.69 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  5.358 μs | 101.606 μs |  5.569 μs | 2.254 μs |  1.35 |    1.57 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         | 12.482 μs | 287.460 μs | 15.757 μs | 3.465 μs |  3.14 |    4.27 |    6 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  9.117 μs | 112.338 μs |  6.158 μs | 5.738 μs |  2.30 |    1.99 |    5 |     416 B |        7.43 |
| GetAllShardIds                   | 50         |  6.212 μs | 106.642 μs |  5.845 μs | 3.014 μs |  1.57 |    1.69 |    3 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  7.712 μs | 139.294 μs |  7.635 μs | 3.536 μs |  1.94 |    2.17 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  8.049 μs | 107.349 μs |  5.884 μs | 4.757 μs |  2.03 |    1.84 |    4 |     152 B |        2.71 |
