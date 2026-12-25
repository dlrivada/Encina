```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.4 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.621 μs** | **166.722 μs** |  **9.139 μs** | **2.674 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.874 μs | 168.029 μs |  9.210 μs | 2.013 μs |  2.12 |    3.17 |    3 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  6.419 μs | 148.460 μs |  8.138 μs | 1.882 μs |  1.98 |    2.83 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  9.070 μs | 155.994 μs |  8.551 μs | 5.228 μs |  2.79 |    3.20 |    6 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  8.303 μs | 143.601 μs |  7.871 μs | 4.227 μs |  2.56 |    2.94 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  6.950 μs | 145.113 μs |  7.954 μs | 2.474 μs |  2.14 |    2.83 |    4 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  6.870 μs | 142.437 μs |  7.807 μs | 2.764 μs |  2.11 |    2.78 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 10.191 μs | 186.701 μs | 10.234 μs | 4.827 μs |  3.14 |    3.76 |    6 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.091 μs** | **119.493 μs** |  **6.550 μs** | **3.816 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.085 μs | 112.250 μs |  6.153 μs | 2.634 μs |  1.39 |    1.57 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.867 μs | 125.267 μs |  6.866 μs | 3.305 μs |  1.57 |    1.76 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.501 μs | 122.438 μs |  6.711 μs | 3.925 μs |  1.71 |    1.77 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 12.929 μs | 215.784 μs | 11.828 μs | 6.710 μs |  2.95 |    3.10 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.628 μs | 167.934 μs |  9.205 μs | 2.334 μs |  1.74 |    2.27 |    3 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  6.941 μs | 118.306 μs |  6.485 μs | 3.756 μs |  1.58 |    1.69 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  8.199 μs | 104.603 μs |  5.734 μs | 5.168 μs |  1.87 |    1.65 |    4 |     200 B |        1.79 |
