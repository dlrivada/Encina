```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median    | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|----------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **11.884 μs** | **228.133 μs** | **12.505 μs** |  **6.316 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.081 μs | 172.761 μs |  9.470 μs |  2.110 μs |  1.22 |    1.91 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.351 μs | 171.164 μs |  9.382 μs |  2.460 μs |  1.26 |    1.91 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          | 10.410 μs | 212.131 μs | 11.628 μs |  5.089 μs |  1.79 |    2.44 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 14.080 μs | 167.190 μs |  9.164 μs | 15.799 μs |  2.42 |    2.38 |    2 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  9.603 μs | 217.188 μs | 11.905 μs |  3.416 μs |  1.65 |    2.44 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          | 10.023 μs | 199.593 μs | 10.940 μs |  4.958 μs |  1.72 |    2.31 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 11.351 μs | 211.066 μs | 11.569 μs |  6.340 μs |  1.95 |    2.50 |    2 |     200 B |        1.79 |
|                                  |            |           |            |           |           |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **11.684 μs** | **206.347 μs** | **11.311 μs** |  **6.218 μs** |  **1.00** |    **0.00** |    **3** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.597 μs | 122.387 μs |  6.708 μs |  3.266 μs |  0.97 |    1.14 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  6.914 μs | 115.953 μs |  6.356 μs |  4.178 μs |  1.02 |    1.11 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  8.242 μs | 120.872 μs |  6.625 μs |  5.201 μs |  1.22 |    1.21 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 12.157 μs | 118.604 μs |  6.501 μs |  8.898 μs |  1.79 |    1.43 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.503 μs | 125.524 μs |  6.880 μs |  4.305 μs |  1.11 |    1.20 |    1 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  9.320 μs | 155.487 μs |  8.523 μs |  5.585 μs |  1.38 |    1.49 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         | 10.726 μs | 131.623 μs |  7.215 μs |  7.189 μs |  1.58 |    1.41 |    3 |     200 B |        1.79 |
