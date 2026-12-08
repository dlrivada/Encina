```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.774 μs** | **161.187 μs** |  **8.835 μs** | **2.865 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.086 μs | 163.161 μs |  8.943 μs | 2.064 μs |  1.91 |    2.66 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  7.323 μs | 155.158 μs |  8.505 μs | 2.615 μs |  1.97 |    2.57 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  8.666 μs | 164.855 μs |  9.036 μs | 3.717 μs |  2.33 |    2.80 |    3 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.738 μs | 152.618 μs |  8.366 μs | 5.080 μs |  2.62 |    2.74 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  7.858 μs | 155.726 μs |  8.536 μs | 3.055 μs |  2.11 |    2.62 |    2 |     104 B |        1.86 |
| GetShardConnectionString         | 3          | 10.223 μs | 212.753 μs | 11.662 μs | 4.017 μs |  2.75 |    3.53 |    5 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          | 10.342 μs | 182.490 μs | 10.003 μs | 4.738 μs |  2.78 |    3.16 |    5 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.791 μs** | **136.357 μs** |  **7.474 μs** | **3.576 μs** |  **1.00** |    **0.00** |    **3** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.802 μs | 154.366 μs |  8.461 μs | 2.073 μs |  1.44 |    1.91 |    2 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  6.663 μs | 134.564 μs |  7.376 μs | 2.515 μs |  1.41 |    1.70 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  8.216 μs | 153.424 μs |  8.410 μs | 3.547 μs |  1.74 |    1.97 |    3 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 11.698 μs | 144.493 μs |  7.920 μs | 7.383 μs |  2.48 |    2.10 |    6 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  8.045 μs | 139.960 μs |  7.672 μs | 3.787 μs |  1.71 |    1.83 |    3 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  9.692 μs | 195.776 μs | 10.731 μs | 3.687 μs |  2.06 |    2.47 |    5 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  9.374 μs | 144.110 μs |  7.899 μs | 5.210 μs |  1.99 |    1.94 |    4 |     144 B |        2.57 |
