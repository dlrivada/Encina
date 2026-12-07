```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.25 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **8.095 μs** | **163.824 μs** |  **8.980 μs** | **2.976 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.274 μs | 153.271 μs |  8.401 μs | 2.876 μs |  1.80 |    2.31 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  7.404 μs | 153.613 μs |  8.420 μs | 2.805 μs |  1.83 |    2.32 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 10.029 μs | 203.778 μs | 11.170 μs | 3.837 μs |  2.48 |    3.09 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.015 μs | 158.387 μs |  8.682 μs | 5.210 μs |  2.48 |    2.57 |    3 |     408 B |        7.29 |
| GetAllShardIds                   | 3          | 10.303 μs | 225.562 μs | 12.364 μs | 3.427 μs |  2.55 |    3.37 |    4 |     104 B |        1.86 |
| GetShardConnectionString         | 3          | 10.001 μs | 186.098 μs | 10.201 μs | 5.339 μs |  2.47 |    2.89 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  9.996 μs | 164.104 μs |  8.995 μs | 5.270 μs |  2.47 |    2.63 |    3 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **8.276 μs** | **141.504 μs** |  **7.756 μs** | **4.329 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.790 μs | 152.202 μs |  8.343 μs | 2.144 μs |  1.34 |    1.77 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  7.040 μs | 150.655 μs |  8.258 μs | 2.515 μs |  1.39 |    1.77 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  8.129 μs | 137.035 μs |  7.511 μs | 3.908 μs |  1.61 |    1.70 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 10.863 μs | 143.525 μs |  7.867 μs | 6.402 μs |  2.15 |    1.93 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  8.055 μs | 140.588 μs |  7.706 μs | 3.736 μs |  1.59 |    1.73 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  9.251 μs | 177.606 μs |  9.735 μs | 3.888 μs |  1.83 |    2.14 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  9.562 μs | 143.424 μs |  7.862 μs | 5.270 μs |  1.89 |    1.84 |    3 |     144 B |        2.57 |
