```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.1 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **8.092 μs** | **161.052 μs** |  **8.828 μs** | **3.126 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.722 μs | 160.186 μs |  8.780 μs | 1.663 μs |  1.62 |    2.30 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  8.763 μs | 197.284 μs | 10.814 μs | 2.635 μs |  2.11 |    2.86 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 10.069 μs | 206.483 μs | 11.318 μs | 3.837 μs |  2.43 |    3.05 |    4 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.089 μs | 154.331 μs |  8.459 μs | 5.240 μs |  2.43 |    2.46 |    5 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  7.785 μs | 156.100 μs |  8.556 μs | 3.006 μs |  1.88 |    2.31 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  7.888 μs | 165.718 μs |  9.084 μs | 2.855 μs |  1.90 |    2.43 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          |  9.698 μs | 150.788 μs |  8.265 μs | 5.209 μs |  2.34 |    2.39 |    3 |     200 B |        1.79 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **8.386 μs** | **121.710 μs** |  **6.671 μs** | **5.650 μs** |  **1.00** |    **0.00** |    **1** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.418 μs | 130.347 μs |  7.145 μs | 2.424 μs |  1.12 |    1.36 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  7.056 μs | 140.887 μs |  7.722 μs | 2.815 μs |  1.23 |    1.48 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.931 μs | 135.913 μs |  7.450 μs | 3.817 μs |  1.38 |    1.48 |    1 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 12.273 μs | 167.477 μs |  9.180 μs | 7.013 μs |  2.14 |    1.96 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.140 μs | 130.052 μs |  7.129 μs | 3.196 μs |  1.25 |    1.39 |    1 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.820 μs | 169.034 μs |  9.265 μs | 3.678 μs |  1.54 |    1.79 |    1 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.511 μs | 130.047 μs |  7.128 μs | 5.741 μs |  1.66 |    1.52 |    2 |     200 B |        1.79 |
