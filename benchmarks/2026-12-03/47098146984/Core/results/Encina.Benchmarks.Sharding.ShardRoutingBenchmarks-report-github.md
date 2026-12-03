```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.94 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.024 μs** | **140.813 μs** |  **7.718 μs** | **2.336 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  4.627 μs | 119.201 μs |  6.534 μs | 1.282 μs |  2.60 |    4.72 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  7.206 μs | 151.849 μs |  8.323 μs | 2.810 μs |  4.04 |    6.36 |    3 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 10.241 μs | 209.315 μs | 11.473 μs | 4.755 μs |  5.74 |    8.85 |    5 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.553 μs | 152.743 μs |  8.372 μs | 5.944 μs |  5.36 |    7.10 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  7.420 μs | 167.565 μs |  9.185 μs | 2.494 μs |  4.16 |    6.87 |    3 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  7.768 μs | 163.315 μs |  8.952 μs | 3.587 μs |  4.36 |    6.84 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  7.687 μs | 159.840 μs |  8.761 μs | 4.152 μs |  4.31 |    6.72 |    3 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **10.734 μs** | **219.374 μs** | **12.025 μs** | **4.498 μs** |  **1.00** |    **0.00** |    **5** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  7.284 μs | 155.213 μs |  8.508 μs | 3.144 μs |  1.42 |    1.90 |    3 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  5.594 μs |  95.608 μs |  5.241 μs | 3.347 μs |  1.09 |    1.24 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  7.838 μs | 116.148 μs |  6.366 μs | 4.658 μs |  1.53 |    1.58 |    4 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  9.336 μs |  96.087 μs |  5.267 μs | 7.031 μs |  1.82 |    1.55 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  6.838 μs | 107.339 μs |  5.884 μs | 4.358 μs |  1.33 |    1.43 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  7.414 μs | 114.450 μs |  6.273 μs | 4.040 μs |  1.44 |    1.54 |    4 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  8.790 μs | 105.649 μs |  5.791 μs | 6.983 μs |  1.71 |    1.57 |    4 |     144 B |        2.57 |
