```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **6.469 μs** | **135.804 μs** |  **7.444 μs** | **2.363 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 6.052 μs | 144.404 μs |  7.915 μs | 1.853 μs |  2.00 |    2.89 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          | 7.648 μs | 181.356 μs |  9.941 μs | 2.273 μs |  2.53 |    3.63 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 8.496 μs | 184.564 μs | 10.117 μs | 3.024 μs |  2.81 |    3.76 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 8.439 μs | 147.161 μs |  8.066 μs | 4.287 μs |  2.80 |    3.17 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          | 6.390 μs | 133.775 μs |  7.333 μs | 2.384 μs |  2.12 |    2.75 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 6.503 μs | 137.126 μs |  7.516 μs | 2.513 μs |  2.15 |    2.81 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 8.186 μs | 138.398 μs |  7.586 μs | 3.866 μs |  2.71 |    3.00 |    3 |     200 B |        1.79 |
|                                  |            |          |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **7.464 μs** | **149.449 μs** |  **8.192 μs** | **3.084 μs** |  **1.00** |    **0.00** |    **4** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 5.274 μs | 108.840 μs |  5.966 μs | 2.063 μs |  1.41 |    1.80 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         | 7.748 μs | 184.722 μs | 10.125 μs | 2.033 μs |  2.07 |    2.97 |    5 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         | 6.456 μs | 111.911 μs |  6.134 μs | 3.375 μs |  1.72 |    1.94 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 8.960 μs | 108.321 μs |  5.937 μs | 5.898 μs |  2.39 |    2.14 |    6 |     968 B |        8.64 |
| GetAllShardIds                   | 50         | 5.775 μs | 112.152 μs |  6.147 μs | 2.454 μs |  1.54 |    1.88 |    1 |     480 B |        4.29 |
| GetShardConnectionString         | 50         | 6.326 μs | 113.837 μs |  6.240 μs | 2.834 μs |  1.69 |    1.95 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 7.408 μs | 112.328 μs |  6.157 μs | 4.277 μs |  1.98 |    2.03 |    3 |     200 B |        1.79 |
