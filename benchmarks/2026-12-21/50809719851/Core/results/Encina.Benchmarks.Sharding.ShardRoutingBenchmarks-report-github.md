```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **8.560 μs** | **177.847 μs** |  **9.748 μs** | **3.836 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.578 μs | 184.960 μs | 10.138 μs | 2.043 μs |  2.00 |    3.13 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.675 μs | 176.237 μs |  9.660 μs | 2.544 μs |  2.03 |    3.02 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  8.759 μs | 171.662 μs |  9.409 μs | 3.625 μs |  2.32 |    3.07 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.829 μs | 184.732 μs | 10.126 μs | 5.368 μs |  2.86 |    3.45 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  9.925 μs | 230.264 μs | 12.622 μs | 2.884 μs |  2.63 |    3.94 |    3 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  9.661 μs | 220.837 μs | 12.105 μs | 2.955 μs |  2.56 |    3.79 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 10.232 μs | 184.305 μs | 10.102 μs | 4.917 μs |  2.71 |    3.38 |    4 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.848 μs** | **144.539 μs** |  **7.923 μs** | **3.425 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.747 μs | 139.133 μs |  7.626 μs | 2.384 μs |  1.51 |    1.87 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.921 μs | 138.364 μs |  7.584 μs | 2.805 μs |  1.55 |    1.87 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  8.162 μs | 142.920 μs |  7.834 μs | 3.836 μs |  1.83 |    1.99 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.356 μs | 139.382 μs |  7.640 μs | 7.280 μs |  2.54 |    2.19 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.972 μs | 155.818 μs |  8.541 μs | 3.385 μs |  1.78 |    2.11 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.032 μs | 144.670 μs |  7.930 μs | 3.645 μs |  1.80 |    2.00 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 11.935 μs | 221.453 μs | 12.139 μs | 5.138 μs |  2.67 |    3.04 |    4 |     200 B |        1.79 |
