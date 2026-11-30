```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |---------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **2.347 μs** |  **7.084 μs** | **0.3883 μs** |  **1.02** |    **0.20** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          | 1.544 μs |  3.214 μs | 0.1762 μs |  0.67 |    0.11 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          | 2.222 μs |  2.440 μs | 0.1337 μs |  0.96 |    0.14 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 2.835 μs | 13.009 μs | 0.7131 μs |  1.23 |    0.31 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 4.707 μs |  5.176 μs | 0.2837 μs |  2.04 |    0.29 |    3 |     416 B |        7.43 |
| GetAllShardIds                   | 3          | 2.544 μs |  5.003 μs | 0.2742 μs |  1.10 |    0.18 |    2 |     104 B |        1.86 |
| GetShardConnectionString         | 3          | 2.604 μs |  6.509 μs | 0.3568 μs |  1.13 |    0.20 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          | 4.460 μs | 12.292 μs | 0.6738 μs |  1.93 |    0.36 |    3 |     152 B |        2.71 |
|                                  |            |          |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **3.094 μs** |  **7.121 μs** | **0.3903 μs** |  **1.01** |    **0.15** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         | 2.050 μs |  4.769 μs | 0.2614 μs |  0.67 |    0.10 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         | 2.370 μs |  3.083 μs | 0.1690 μs |  0.77 |    0.09 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         | 3.787 μs |  1.934 μs | 0.1060 μs |  1.24 |    0.13 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 5.817 μs | 10.066 μs | 0.5518 μs |  1.90 |    0.25 |    3 |     416 B |        7.43 |
| GetAllShardIds                   | 50         | 3.319 μs |  7.640 μs | 0.4188 μs |  1.08 |    0.16 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         | 3.689 μs |  5.747 μs | 0.3150 μs |  1.20 |    0.15 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         | 4.506 μs |  7.493 μs | 0.4107 μs |  1.47 |    0.19 |    2 |     152 B |        2.71 |
